#region Usings

using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetPlayerTrends;

/// <summary>Handles <see cref="GetPlayerTrendsQuery"/> from the stored per-match metrics: the player's last matches up to
/// this one against the ones before them. A match without stored metrics gives no players.</summary>
public class GetPlayerTrendsHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetPlayerTrendsHandler> logger)
	: IRequestHandler<GetPlayerTrendsQuery, ErrorOr<PlayerTrendsDto>>
{
	#region Public Fields

	/// <summary>Matches in each of the two compared windows.</summary>
	public const int WindowMatches = 10;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<PlayerTrendsDto>> Handle(GetPlayerTrendsQuery request, CancellationToken cancellationToken)
	{
		var match = await dbContext.MatchResults.AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.MatchResultId, cancellationToken);
		if (match is null)
		{
			return new PlayerTrendsDto([]);
		}

		var players = await dbContext.PlayerMatchMetrics
			.Where(m => m.MatchResultId == match.Id)
			.Select(m => m.SteamId64)
			.Distinct()
			.ToListAsync(cancellationToken);
		if (players.Count == 0)
		{
			return new PlayerTrendsDto([]);
		}

		// Only the two comparison windows of each player are loaded, not their whole history.
		var appearances = await (
			from metric in dbContext.PlayerMatchMetrics
			join played in dbContext.MatchResults on metric.MatchResultId equals played.Id
			where players.Contains(metric.SteamId64) && played.PlayedAtUtc <= match.PlayedAtUtc
			select new { metric.SteamId64, metric.MatchResultId, played.PlayedAtUtc }).Distinct().ToListAsync(cancellationToken);
		var windowMatchIds = appearances
			.GroupBy(a => a.SteamId64)
			.SelectMany(g => g.OrderByDescending(a => a.PlayedAtUtc).Take(2 * WindowMatches))
			.Select(a => a.MatchResultId)
			.Distinct()
			.ToList();

		var history = await (
			from metric in dbContext.PlayerMatchMetrics.AsNoTracking()
			join played in dbContext.MatchResults on metric.MatchResultId equals played.Id
			where players.Contains(metric.SteamId64) && windowMatchIds.Contains(metric.MatchResultId)
			select new { Metric = metric, played.PlayedAtUtc }).ToListAsync(cancellationToken);

		var name = await LoadNamesAsync(match.Id, players, cancellationToken);
		var trends = history
			.GroupBy(h => h.Metric.SteamId64)
			.Select(g =>
			{
				var matches = g.GroupBy(h => (h.PlayedAtUtc, h.Metric.MatchResultId))
					.OrderByDescending(x => x.Key.PlayedAtUtc)
					.Select(x => x.Select(h => h.Metric).ToList())
					.ToList();
				var recent = matches.Take(WindowMatches).ToList();
				var previous = matches.Skip(WindowMatches).Take(WindowMatches).ToList();
				return new PlayerTrendDto(g.Key.ToString(), name(g.Key), recent.Count, previous.Count, Compare(g.Key, recent, previous));
			})
			.OrderBy(t => t.PlayerName, StringComparer.OrdinalIgnoreCase)
			.ToList();

		return new PlayerTrendsDto(trends);
	}

	#endregion

	#region Private Methods

	// Demo names live in the timeline; without a readable one the roster and FACEIT names still identify the players.
	private async Task<Func<long, string>> LoadNamesAsync(Guid matchResultId, List<long> players, CancellationToken cancellationToken)
	{
		var loaded = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		if (!loaded.IsError)
		{
			return AnalysisContext.Create(loaded.Value.Stored.Timeline, loaded.Value.OurTeam).Name;
		}

		var known = await PlayerNameResolver.LoadKnownNamesAsync(dbContext, players, cancellationToken);
		return steamId64 => PlayerNameResolver.Choose(steamId64, null, known);
	}

	private static List<MetricTrendDto> Compare(long steamId64, List<List<PlayerMatchMetric>> recent, List<List<PlayerMatchMetric>> previous)
	{
		var before = Sum(steamId64, previous).ToDictionary(m => (m.Side, m.Id, m.Variant));

		return Sum(steamId64, recent)
			.Where(now => MetricTrend.IsComparable(now.Id) && now.Status == PlayerMetricStatus.Ok)
			.Select(now => (Now: now, Before: before.GetValueOrDefault((now.Side, now.Id, now.Variant))))
			.Where(x => x.Before?.Status == PlayerMetricStatus.Ok)
			.Select(x => new MetricTrendDto(
				x.Now.Variant is null ? $"{x.Now.Id}:{x.Now.Side}" : $"{x.Now.Id}:{x.Now.Side}:{x.Now.Variant}",
				x.Now.Numerator,
				x.Now.SampleSize,
				x.Before!.Numerator,
				x.Before.SampleSize,
				MetricTrend.Compare(x.Now.Id, x.Now.Numerator, x.Now.SampleSize, x.Before.Numerator, x.Before.SampleSize)))
			.ToList();
	}

	private static IReadOnlyList<PlayerMetric> Sum(long steamId64, List<List<PlayerMatchMetric>> matches) =>
		PlayerMetricCombiner
			.Combine(matches.Select(rows => new MatchPlayerMetrics(null, [new PlayerMetrics(steamId64, "", rows.Select(ToMetric).ToList())])))
			.SingleOrDefault()?.Metrics ?? [];

	private static PlayerMetric ToMetric(PlayerMatchMetric row) => new(
		(PlayerMetricId)row.MetricId,
		row.Side,
		row.Variant.Length == 0 ? null : row.Variant,
		row.Numerator,
		row.SampleSize,
		row.Collected)
	{
		ZoneCounts = row.ZoneCountsJson is null ? null : JsonSerializer.Deserialize<Dictionary<string, int>>(row.ZoneCountsJson)
	};

	#endregion
}
