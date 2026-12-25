#region Usings

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;

#endregion

namespace HarnasHub.Benchmarks;

/// <summary>One run of the tool: reads every demo of the folder, skips the unusable ones and writes
/// <c>benchmarks.json</c>, <c>report.json</c> and the <c>roles.template.json</c> to fill in.</summary>
public class BenchmarkRun(IDemoParser parser, TextWriter log)
{
	#region Private Fields

	// Demos still packed; they are reported so a folder of archives doesn't look empty for no reason.
	private static readonly string[] PackedExtensions = [".zst", ".gz", ".bz2", ".zip", ".rar", ".7z"];

	private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
	{
		WriteIndented = true,
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
		Converters = { new JsonStringEnumConverter() }
	};

	#endregion

	#region Public Methods

	/// <summary>Processes the folder and writes the files; returns what happened to each demo.</summary>
	public async Task<RunReport> ExecuteAsync(BenchmarkOptions options, CancellationToken cancellationToken)
	{
		var roles = options.RolesFile is { } rolesFile
			? RoleMap.Parse(await File.ReadAllTextAsync(rolesFile, cancellationToken))
			: RoleMap.Empty;

		var reader = new DemoMetricsReader(parser, Path.Combine(options.OutputFolder, "timelines"));
		var processed = new List<ProcessedDemo>();
		var skipped = new List<SkippedDemo>();
		var matches = new List<MatchPlayerMetrics>();
		var seen = new Dictionary<string, string>();

		var files = Directory.EnumerateFiles(options.DemoFolder, "*", SearchOption.AllDirectories)
			.Where(f => !f.StartsWith(options.OutputFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			.Order(StringComparer.OrdinalIgnoreCase)
			.ToList();

		foreach (var path in files)
		{
			cancellationToken.ThrowIfCancellationRequested();
			var name = Path.GetRelativePath(options.DemoFolder, path);
			var extension = Path.GetExtension(path).ToLowerInvariant();

			if (extension != ".dem")
			{
				if (PackedExtensions.Contains(extension))
				{
					Skip(name, "spakowany plik, rozpakuj do .dem");
				}

				continue;
			}

			try
			{
				var hash = await DemoMetricsReader.HashAsync(path, cancellationToken);
				if (seen.TryGetValue(hash, out var original))
				{
					Skip(name, $"duplikat pliku {original}");
					continue;
				}

				var demo = await reader.ReadAsync(path, hash, cancellationToken);
				seen[hash] = name;
				matches.Add(demo.Metrics);
				processed.Add(new ProcessedDemo(name, demo.Metrics.MapName!.Value, demo.Rounds, demo.PositionSamples, demo.FromCache));
				log.WriteLine($"OK       {name}: {demo.Metrics.MapName}, rundy {demo.Rounds}, próbki pozycji {demo.PositionSamples}");
			}
			catch (UnusableDemoException ex)
			{
				Skip(name, ex.Message);
			}
			catch (UnsupportedDemoVersionException ex)
			{
				Skip(name, $"nowsza wersja CS2 niż obsługuje parser (protokół {ex.NetworkProtocol})");
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				// A damaged demo surfaces as whatever the parsing library happens to throw.
				Skip(name, $"nie udało się odczytać ({ex.GetType().Name}: {ex.Message})");
			}
		}

		var report = new RunReport(processed, skipped);
		await WriteAsync(options, report, matches, roles, cancellationToken);
		return report;

		void Skip(string file, string reason)
		{
			skipped.Add(new SkippedDemo(file, reason));
			log.WriteLine($"POMINIĘTO {file}: {reason}");
		}
	}

	#endregion

	#region Private Methods

	private async Task WriteAsync(
		BenchmarkOptions options, RunReport report, List<MatchPlayerMetrics> matches, RoleMap roles, CancellationToken cancellationToken)
	{
		Directory.CreateDirectory(options.OutputFolder);
		await SaveAsync("report.json", report);

		log.WriteLine($"Demki: {report.Demos.Count} użyte, {report.Skipped.Count} pominięte.");

		// With nothing usable the values of an earlier run are left alone.
		if (matches.Count == 0)
		{
			log.WriteLine("Brak danych: żadna demka nie nadaje się do liczenia.");
			return;
		}

		var rows = BenchmarkAggregator.Aggregate(matches, roles, options.MinimumPlayers);
		await SaveAsync("benchmarks.json", new BenchmarkFile(
			DateTime.UtcNow, DemoTimelineSerializer.CurrentParserVersion, options.MinimumPlayers, matches.Count, rows));

		// Keys are what --roles expects; the name is a comment so the roles can be filled in by hand.
		var players = matches.SelectMany(m => m.Players)
			.GroupBy(p => p.SteamId64)
			.OrderBy(g => g.Last().Name, StringComparer.OrdinalIgnoreCase)
			.Select(g => $"  \"{g.Key}\": \"\", // {g.Last().Name.ReplaceLineEndings(" ")} (demki: {g.Count()})");
		await File.WriteAllTextAsync(
			Path.Combine(options.OutputFolder, "roles.template.json"),
			$"{{\n{string.Join('\n', players)}\n}}\n",
			cancellationToken);

		log.WriteLine($"Grupy z wartością: {rows.Count(r => r.Status == BenchmarkRow.Ok)} z {rows.Count} (reszta: brak danych).");
		log.WriteLine($"Wyniki: {options.OutputFolder}");

		async Task SaveAsync<T>(string file, T content)
		{
			await using var stream = File.Create(Path.Combine(options.OutputFolder, file));
			await JsonSerializer.SerializeAsync(stream, content, Json, cancellationToken);
		}
	}

	#endregion
}
