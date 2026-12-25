#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Tendencies;

/// <summary>Where a source of opponent facts comes from.</summary>
public enum OpponentSourceKind
{
	Match = 0,
	Upload = 1,
	FaceitDownload = 2
}

/// <summary>Whether a source counts towards the opponent's numbers, and why not.</summary>
public enum OpponentSourceStatus
{
	Included = 0,
	Duplicate = 1,
	TeamUnknown = 2,
	Unreadable = 3,
	MapOutsidePool = 4
}

/// <summary>One demo of the opponent (our match or an uploaded one); <paramref name="Facts"/> is set only when the source can count.</summary>
public record OpponentFactsItem(
	OpponentSourceKind Kind,
	Guid SourceId,
	MapName? Map,
	DateTime? PlayedAtUtc,
	int RoundsCount,
	int? OurScore,
	int? OpponentScore,
	OpponentSourceStatus Status,
	OpponentDemoFacts? Facts);

/// <summary>Every source of facts about one opponent: <paramref name="Matches"/> counts all our recorded matches against them,
/// <paramref name="MatchesWithDemo"/> those with a timeline.</summary>
public record OpponentFactsSet(int Matches, int MatchesWithDemo, IReadOnlyList<OpponentFactsItem> Items)
{
	/// <summary>The sources that count, duplicates left out.</summary>
	public IEnumerable<OpponentFactsItem> Included => Items.Where(i => i.Status == OpponentSourceStatus.Included);
}

/// <summary>Reads the facts about one opponent from the uploaded demos (stored facts) and from our newest matches against them
/// (timelines, extracted in memory); nothing is written, so there is nothing to invalidate.</summary>
public static class OpponentDemoFactsSource
{
	#region Public Fields

	/// <summary>How many of the newest analysed matches against the opponent are read.</summary>
	public const int MaxMatches = 20;

	#endregion

	#region Public Methods

	/// <summary>Our matches (newest first) then uploaded demos (oldest first), duplicates marked.</summary>
	public static async Task<OpponentFactsSet> LoadAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger logger, string opponentKey, CancellationToken cancellationToken)
	{
		var matches = MatchesAgainst(dbContext, opponentKey);
		var total = await matches.CountAsync(cancellationToken);
		var withDemo = await matches.CountAsync(r => dbContext.MatchDemoAnalyses.Any(a => a.MatchResultId == r.Id), cancellationToken);

		var items = (await LoadMatchesAsync(dbContext, fileStorage, logger, opponentKey, cancellationToken))
			.Concat(await LoadUploadsAsync(dbContext, opponentKey, cancellationToken))
			.ToList();

		return new OpponentFactsSet(total, withDemo, OpponentDemoDeduplicator.Mark(items));
	}

	/// <summary>SteamID64s of the opponent's side in our analysed matches against them.</summary>
	public static async Task<HashSet<long>> OpponentIdsFromOurMatchesAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger logger, string opponentKey, CancellationToken cancellationToken)
	{
		var items = await LoadMatchesAsync(dbContext, fileStorage, logger, opponentKey, cancellationToken);
		return items.Where(i => i.Facts is not null).SelectMany(i => i.Facts!.Players).Select(p => p.SteamId64).Where(id => id != 0).ToHashSet();
	}

	#endregion

	#region Private Methods

	private static IQueryable<MatchResult> MatchesAgainst(IApplicationDbContext dbContext, string opponentKey) =>
		dbContext.MatchResults.AsNoTracking().Where(r => r.Opponent.Trim().ToLower() == opponentKey);

	private static async Task<List<OpponentFactsItem>> LoadMatchesAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger logger, string opponentKey, CancellationToken cancellationToken)
	{
		var results = await MatchesAgainst(dbContext, opponentKey)
			.Where(r => dbContext.MatchDemoAnalyses.Any(a => a.MatchResultId == r.Id))
			.OrderByDescending(r => r.PlayedAtUtc)
			.Take(MaxMatches)
			.ToListAsync(cancellationToken);
		if (results.Count == 0)
		{
			return [];
		}

		var loaded = await MatchTimelineLoader.LoadManyRawAsync(dbContext, fileStorage, logger, results, cancellationToken);
		HashSet<long>? known = null;
		var items = new List<OpponentFactsItem>();

		foreach (var result in results)
		{
			var item = new OpponentFactsItem(
				OpponentSourceKind.Match, result.Id, ParseMap(result.MapName), result.PlayedAtUtc, 0,
				result.OurScore, result.OpponentScore, OpponentSourceStatus.Unreadable, null);
			if (!loaded.TryGetValue(result.Id, out var match))
			{
				items.Add(item);
				continue;
			}

			var timeline = match.Stored.Timeline;
			item = item with { Map = timeline.MapName, RoundsCount = timeline.Rounds.Count };
			if (timeline.MapName is null)
			{
				items.Add(item with { Status = OpponentSourceStatus.MapOutsidePool });
				continue;
			}

			var team = OpponentSideDetector.DetectOpposite(timeline.Rounds, match.OurTeam.ToHashSet())
				?? OpponentSideDetector.Detect(timeline.Rounds, known ??= await OpponentDemoProcessor.KnownOpponentIdsAsync(dbContext, opponentKey, cancellationToken));
			items.Add(team is null
				? item with { Status = OpponentSourceStatus.TeamUnknown }
				: item with
				{
					Status = OpponentSourceStatus.Included,
					Facts = OpponentFactsExtractor.Extract(timeline, OpponentSideDetector.TeamRoster(timeline.Rounds, team).ToHashSet())
				});
		}

		return items;
	}

	private static async Task<List<OpponentFactsItem>> LoadUploadsAsync(
		IApplicationDbContext dbContext, string opponentKey, CancellationToken cancellationToken)
	{
		var rows = await dbContext.OpponentDemoAnalyses.AsNoTracking()
			.Where(a => a.OpponentKey == opponentKey)
			.OrderBy(a => a.CreatedAtUtc)
			.Select(a => new { a.Id, a.Source, a.MapName, a.PlayedAtUtc, a.RoundsCount, a.FactsJson })
			.ToListAsync(cancellationToken);

		return rows.Select(row =>
		{
			var facts = OpponentFactsSerializer.Deserialize(row.FactsJson);
			var status = row.MapName is null ? OpponentSourceStatus.MapOutsidePool
				: row.FactsJson is null ? OpponentSourceStatus.TeamUnknown
				: facts is null ? OpponentSourceStatus.Unreadable
				: OpponentSourceStatus.Included;

			return new OpponentFactsItem(
				row.Source == OpponentDemoSource.Upload ? OpponentSourceKind.Upload : OpponentSourceKind.FaceitDownload,
				row.Id, row.MapName, row.PlayedAtUtc, row.RoundsCount, null, null, status,
				status == OpponentSourceStatus.Included ? facts : null);
		}).ToList();
	}

	private static MapName? ParseMap(string? name) =>
		Enum.TryParse<MapName>(name, ignoreCase: true, out var map) && Enum.IsDefined(map) ? map : null;

	#endregion
}
