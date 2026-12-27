#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>What was read: the requested side's rounds, the table's training rounds and the match counts.</summary>
public record PlayData(List<SideRound> Rounds, List<TableRound> Table, int Matches, int Skipped);

/// <summary>Reads timelines one at a time past <c>TimelineMemoryCache</c>, keeping only the extract. The same game counts
/// once, and the requested source is read first so that it wins over a copy in the other one.</summary>
public static class BestPlaysLoader
{
	#region Public Methods

	/// <summary>Loads the requested map and source; with <paramref name="forTable"/> every other match is read too, for
	/// the frequency table.</summary>
	public static async Task<PlayData> LoadAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		MapName map,
		MapSide side,
		PlaySource source,
		bool forTable,
		Action<double> progress,
		CancellationToken cancellationToken)
	{
		var pro = (await dbContext.TrainingDemos.AsNoTracking().ToListAsync(cancellationToken))
			.Select(d => new Entry(PlaySource.Pro, d.TimelineObjectKey, d.MapName == map, d.GameSignature, d.SeriesKey, [], [], null, null));
		var own = (await dbContext.MatchDemoAnalyses.AsNoTracking()
				.Join(dbContext.MatchResults.AsNoTracking(), a => a.MatchResultId, r => r.Id, (a, r) => new
				{
					a.ObjectKey,
					a.OurTeamSteamIds,
					a.ExcludedSteamIds,
					r.MapName,
					r.OurScore,
					r.OpponentScore
				})
				.ToListAsync(cancellationToken))
			.Select(m => new Entry(
				PlaySource.Own,
				m.ObjectKey,
				string.Equals(m.MapName, map.ToString(), StringComparison.OrdinalIgnoreCase),
				null,
				null,
				m.OurTeamSteamIds,
				m.ExcludedSteamIds,
				m.OurScore,
				m.OpponentScore));

		var entries = pro.Concat(own)
			.Where(e => forTable || (e.Source == source && e.OnMap))
			.OrderBy(e => e.Source == source && e.OnMap ? 0 : 1)
			.ThenBy(e => e.Signature, StringComparer.Ordinal)
			.ThenBy(e => e.ObjectKey, StringComparer.Ordinal)
			.ToList();

		var data = new PlayData([], [], 0, 0);
		var seen = new HashSet<string>(StringComparer.Ordinal);
		HashSet<long>? roster = null;
		int matches = 0, skipped = 0, done = 0;

		foreach (var entry in entries)
		{
			progress((double)done++ / entries.Count);
			var candidate = entry.Source == source && entry.OnMap;
			if (entry.Signature is { } known && seen.Contains(known))
			{
				continue;
			}

			if (await ReadAsync(fileStorage, logger, entry.ObjectKey, cancellationToken) is not { } timeline)
			{
				skipped += candidate ? 1 : 0;
				continue;
			}

			// Keys from the whole stored timeline, as in training; the excluded players only leave the rounds.
			var signature = entry.Signature ?? RoundModelKeys.GameSignature(timeline);
			if (!seen.Add(signature))
			{
				continue;
			}

			var series = entry.Series ?? RoundModelKeys.SeriesKey(timeline);
			timeline = RoundParticipants.Exclude(timeline, entry.Excluded);
			var rounds = RoundStateExtractor.Rounds(timeline);
			if (forTable)
			{
				data.Table.AddRange(PlayExtractor.TableRounds(rounds, series));
			}

			if (!candidate || timeline.MapName != map)
			{
				continue;
			}

			IReadOnlySet<long>? team = null;
			if (entry.Source == PlaySource.Own)
			{
				IReadOnlyList<long> ids = entry.OurTeam;
				if (ids.Count == 0)
				{
					roster ??= await MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken);
					ids = TimelineTeamResolver.ResolveOurTeam(timeline.Rounds, roster, entry.OurScore, entry.OpponentScore);
				}

				if (ids.Count == 0)
				{
					skipped++;
					continue;
				}

				team = ids.ToHashSet();
			}

			var sideRounds = PlayExtractor.SideRounds(timeline, rounds, side, team, signature, series);
			if (sideRounds.Count == 0)
			{
				skipped++;
				continue;
			}

			matches++;
			data.Rounds.AddRange(sideRounds);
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

	#region Private Types

	private sealed record Entry(
		PlaySource Source,
		string ObjectKey,
		bool OnMap,
		string? Signature,
		string? Series,
		List<long> OurTeam,
		List<long> Excluded,
		int? OurScore,
		int? OpponentScore);

	#endregion
}
