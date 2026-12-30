#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Infrastructure.Demos;

#endregion

namespace HarnasHub.PlayDiagnostics;

/// <summary>Reads demos and stored timelines. A parsed demo is anonymised like a pro demo and kept as a timeline in the
/// cache folder, so only the first run is slow.</summary>
internal static class TimelineCache
{
	#region Private Fields

	// A demo takes a few hundred MB, so more at once would mostly wait for the disk.
	private const int ParallelDemos = 3;

	#endregion

	#region Public Methods

	/// <summary>The readable timelines, ordered by file name.</summary>
	public static async Task<List<(string Name, DemoTimeline Timeline)>> ReadAsync(
		IReadOnlyList<string> files, string cacheFolder, CancellationToken cancellationToken)
	{
		Directory.CreateDirectory(cacheFolder);
		var read = new (string Name, DemoTimeline Timeline)?[files.Count];
		await Parallel.ForAsync(
			0,
			files.Count,
			new ParallelOptions { MaxDegreeOfParallelism = ParallelDemos, CancellationToken = cancellationToken },
			async (i, token) =>
			{
				var name = Path.GetFileName(files[i]);
				try
				{
					read[i] = (name, await ReadOneAsync(files[i], cacheFolder, token));
				}
				catch (Exception ex) when (ex is not OperationCanceledException)
				{
					// A damaged demo surfaces as whatever the parsing library happens to throw.
					Console.Error.WriteLine($"POMINIĘTO {name}: {ex.GetType().Name}: {ex.Message}");
				}
			});

		return read.OfType<(string, DemoTimeline)>().ToList();
	}

	#endregion

	#region Private Methods

	private static async Task<DemoTimeline> ReadOneAsync(string path, string cacheFolder, CancellationToken cancellationToken)
	{
		if (!path.EndsWith(".dem", StringComparison.OrdinalIgnoreCase))
		{
			return await LoadAsync(path, cancellationToken);
		}

		var info = new FileInfo(path);
		var cached = Path.Combine(
			cacheFolder, $"{Path.GetFileNameWithoutExtension(path)}.{info.Length}.v{DemoTimelineSerializer.CurrentParserVersion}.json.gz");
		if (File.Exists(cached))
		{
			return await LoadAsync(cached, cancellationToken);
		}

		DemoTimeline timeline;
		await using (var stream = File.OpenRead(path))
		{
			timeline = TimelineAnonymizer.Anonymize(
				await new DemoFileParser().ParseAsync(stream, DemoParseOptions.MatchAnalysis, cancellationToken));
		}

		// Written aside and moved, so an interrupted run leaves no half file.
		var partial = cached + ".partial";
		await using (var stream = File.Create(partial))
		{
			await DemoTimelineSerializer.SerializeAsync(
				stream, timeline, DemoTimelineSerializer.CurrentParserVersion, cancellationToken);
		}

		File.Move(partial, cached, overwrite: true);
		return timeline;
	}

	private static async Task<DemoTimeline> LoadAsync(string path, CancellationToken cancellationToken)
	{
		await using var stream = File.OpenRead(path);
		return (await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken)).Timeline;
	}

	#endregion
}
