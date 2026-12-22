#region Usings

using System.Security.Cryptography;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

#endregion

namespace HarnasHub.Benchmarks;

/// <summary>A demo that can't be used; the message says why.</summary>
public sealed class UnusableDemoException(string message) : Exception(message);

/// <summary>A parsed demo: its metrics for both teams and how much position data was collected.</summary>
public record DemoMetrics(MatchPlayerMetrics Metrics, int Rounds, int PositionSamples, bool FromCache);

/// <summary>Turns one demo into metrics with the same parser settings and calculator as our own matches. The parsed
/// timeline (positions included) is kept under the output folder, named by the demo's content hash.</summary>
public class DemoMetricsReader(IDemoParser parser, string timelineFolder)
{
	#region Public Methods

	/// <summary>SHA-256 of the file, which identifies a demo however it is named.</summary>
	public static async Task<string> HashAsync(string path, CancellationToken cancellationToken)
	{
		await using var stream = File.OpenRead(path);
		return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));
	}

	/// <summary>Parses (or loads) the demo and computes every player's metrics.</summary>
	public async Task<DemoMetrics> ReadAsync(string path, string hash, CancellationToken cancellationToken)
	{
		var cachePath = Path.Combine(timelineFolder, $"{hash}.v{DemoTimelineSerializer.CurrentParserVersion}.json.gz");
		var timeline = await LoadCachedAsync(cachePath, cancellationToken);
		var fromCache = timeline is not null;

		if (timeline is null)
		{
			await using (var stream = File.OpenRead(path))
			{
				timeline = await parser.ParseAsync(stream, DemoParseOptions.MatchAnalysis, cancellationToken);
			}

			EnsureUsable(timeline);
			await SaveAsync(cachePath, timeline, cancellationToken);
		}

		return new DemoMetrics(
			Calculate(timeline),
			timeline.Rounds.Count,
			timeline.Positions.Sum(t => t.Health.Count),
			fromCache);
	}

	/// <summary>Metrics of every player on both teams. The calculators work per side, so naming everybody "ours" gives
	/// each player the numbers they would get in their own team's analysis. No nade library exists for other teams.</summary>
	public static MatchPlayerMetrics Calculate(DemoTimeline timeline)
	{
		var everyone = timeline.Rounds
			.SelectMany(r => r.TerroristSteamIds.Concat(r.CounterTerroristSteamIds))
			.ToHashSet();

		return PlayerMetricCalculator.Calculate(AnalysisContext.Create(timeline, everyone), []);
	}

	#endregion

	#region Private Methods

	private static void EnsureUsable(DemoTimeline timeline)
	{
		if (timeline.MapName is null)
		{
			throw new UnusableDemoException($"mapa spoza puli lub nieodczytana ({timeline.RawMapName ?? "brak nazwy"})");
		}

		if (timeline.Rounds.Count == 0 || timeline.Kills.Count == 0)
		{
			throw new UnusableDemoException("brak rund lub zabójstw (demka ucięta, pusta albo sama rozgrzewka)");
		}
	}

	// An unreadable cache file is just parsed again.
	private static async Task<DemoTimeline?> LoadCachedAsync(string path, CancellationToken cancellationToken)
	{
		if (!File.Exists(path))
		{
			return null;
		}

		try
		{
			await using var stream = File.OpenRead(path);
			return (await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken)).Timeline;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return null;
		}
	}

	// Written aside and moved, so an interrupted run leaves no half file.
	private async Task SaveAsync(string path, DemoTimeline timeline, CancellationToken cancellationToken)
	{
		Directory.CreateDirectory(timelineFolder);
		var partial = path + ".partial";

		await using (var stream = File.Create(partial))
		{
			await DemoTimelineSerializer.SerializeAsync(stream, timeline, DemoTimelineSerializer.CurrentParserVersion, cancellationToken);
		}

		File.Move(partial, path, overwrite: true);
	}

	#endregion
}
