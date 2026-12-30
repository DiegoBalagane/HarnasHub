#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>What was read: the requested side's rounds, the plants of the map, the table's training rounds and the match
/// counts.</summary>
public record PlayData(List<SideRound> Rounds, List<KnownPlant> Plants, List<TableRound> Table, int Matches, int Skipped);

/// <summary>Reads the timelines of the pro demos one at a time past <c>TimelineMemoryCache</c>, keeping only the extract.
/// The same game counts once.</summary>
public static class BestPlaysLoader
{
	#region Public Methods

	/// <summary>Loads the demos of the requested map; with <paramref name="forTable"/> the other maps are read too, for the
	/// frequency table.</summary>
	public static async Task<PlayData> LoadAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		MapName map,
		MapSide side,
		RoundKind kind,
		bool forTable,
		Action<double> progress,
		CancellationToken cancellationToken)
	{
		var demos = (await dbContext.TrainingDemos.AsNoTracking()
				.Where(d => forTable || d.MapName == map)
				.Select(d => new { d.Id, d.MapName, d.PlayedAtUtc, d.GameSignature, d.SeriesKey, d.TimelineObjectKey })
				.ToListAsync(cancellationToken))
			.OrderBy(d => d.MapName == map ? 0 : 1)
			.ThenBy(d => d.GameSignature, StringComparer.Ordinal)
			.ThenBy(d => d.TimelineObjectKey, StringComparer.Ordinal)
			.ToList();

		var data = new PlayData([], [], [], 0, 0);
		var seen = new HashSet<string>(StringComparer.Ordinal);
		int matches = 0, skipped = 0, done = 0;

		foreach (var demo in demos)
		{
			progress((double)done++ / demos.Count);
			var candidate = demo.MapName == map;
			if (seen.Contains(demo.GameSignature))
			{
				continue;
			}

			if (await ReadAsync(fileStorage, logger, demo.TimelineObjectKey, cancellationToken) is not { } timeline)
			{
				skipped += candidate ? 1 : 0;
				continue;
			}

			seen.Add(demo.GameSignature);
			var rounds = RoundStateExtractor.Rounds(timeline);
			if (forTable)
			{
				data.Table.AddRange(PlayExtractor.TableRounds(rounds, demo.SeriesKey));
			}

			if (!candidate || timeline.MapName != map)
			{
				continue;
			}

			var sideRounds = PlayExtractor.SideRounds(
				timeline, rounds, side, new PlayDemo(demo.Id, demo.PlayedAtUtc, demo.GameSignature, demo.SeriesKey), kind);
			if (sideRounds.Count == 0)
			{
				skipped++;
				continue;
			}

			matches++;
			data.Rounds.AddRange(sideRounds.OfKind(kind));
			data.Plants.AddRange(PlayExtractor.Plants(timeline));
		}

		// Ordered by content, so results do not depend on the order the files were stored in.
		var ordered = data.Rounds.OrderBy(r => r.MatchKey, StringComparer.Ordinal).ThenBy(r => r.Number).ToList();
		return data with { Rounds = ordered, Matches = matches, Skipped = skipped };
	}

	#endregion

	#region Private Methods

	private static async Task<DemoTimeline?> ReadAsync(
		IFileStorage fileStorage, ILogger logger, string objectKey, CancellationToken cancellationToken)
	{
		try
		{
			await using var stream = await fileStorage.OpenReadAsync(objectKey, cancellationToken);
			return (await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken)).Timeline;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Pominięto nieczytelną oś czasu {ObjectKey} przy szukaniu najlepszych zagrań", objectKey);
			return null;
		}
	}

	#endregion
}
