#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Keeps the stored metrics of a match in step with its timeline.</summary>
public static class PlayerMetricStore
{
	#region Public Methods

	/// <summary>Replaces the match's rows with the metrics of <paramref name="timeline"/>; the caller saves changes.</summary>
	public static async Task ReplaceAsync(
		IApplicationDbContext dbContext,
		Guid matchResultId,
		DemoTimeline timeline,
		IReadOnlyCollection<long> ourTeamSteamIds,
		IReadOnlyCollection<long> excludedSteamIds,
		CancellationToken cancellationToken)
	{
		var context = AnalysisContext.Create(RoundParticipants.Exclude(timeline, excludedSteamIds), ourTeamSteamIds);
		var library = await LibraryNadeLoader.LoadAsync(dbContext, context.Timeline.MapName, cancellationToken);
		var result = PlayerMetricCalculator.Calculate(context, library);

		var old = await dbContext.PlayerMatchMetrics.Where(m => m.MatchResultId == matchResultId).ToListAsync(cancellationToken);
		dbContext.PlayerMatchMetrics.RemoveRange(old);
		dbContext.PlayerMatchMetrics.AddRange(result.Players.SelectMany(p => p.Metrics.Select(m => ToRow(matchResultId, p.SteamId64, m))));
	}

	/// <summary>Recomputes from the stored timeline after the excluded players changed, and saves. When the timeline can't
	/// be read the excluded players' rows are still removed.</summary>
	public static async Task RecomputeAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Guid matchResultId,
		IReadOnlyCollection<long> excludedSteamIds,
		CancellationToken cancellationToken)
	{
		var loaded = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		if (loaded.IsError)
		{
			var hidden = excludedSteamIds.ToList();
			dbContext.PlayerMatchMetrics.RemoveRange(await dbContext.PlayerMatchMetrics
				.Where(m => m.MatchResultId == matchResultId && hidden.Contains(m.SteamId64))
				.ToListAsync(cancellationToken));
		}
		else
		{
			// The loader has already dropped the excluded players.
			await ReplaceAsync(dbContext, matchResultId, loaded.Value.Stored.Timeline, loaded.Value.OurTeam, [], cancellationToken);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
	}

	#endregion

	#region Private Methods

	private static PlayerMatchMetric ToRow(Guid matchResultId, long steamId64, PlayerMetric metric) => new()
	{
		Id = Guid.NewGuid(),
		MatchResultId = matchResultId,
		SteamId64 = steamId64,
		Side = metric.Side,
		MetricId = (int)metric.Id,
		Variant = metric.Variant ?? string.Empty,
		Numerator = metric.Numerator,
		SampleSize = metric.SampleSize,
		Collected = metric.Collected,
		ZoneCountsJson = metric.ZoneCounts is null ? null : JsonSerializer.Serialize(metric.ZoneCounts)
	};

	#endregion
}
