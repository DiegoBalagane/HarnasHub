#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.Stats.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.Stats.RecalculateDemoStats;

/// <summary>Handles <see cref="RecalculateDemoStatsCommand"/>. A row is rewritten only when its ADR equals the one the
/// timeline gives for the same player: damage is unaffected by the counting rules, so a difference means the row came
/// from another demo or was edited by hand.</summary>
public class RecalculateDemoStatsHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IRealtimeNotifier realtimeNotifier,
	ILogger<RecalculateDemoStatsHandler> logger)
	: IRequestHandler<RecalculateDemoStatsCommand, ErrorOr<RecalculateDemoStatsDto>>
{
	#region Private Fields

	// Older timelines carry no kill list to count from.
	private const int FirstParserVersionWithKills = 3;
	private const double AdrTolerance = 0.05;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<RecalculateDemoStatsDto>> Handle(RecalculateDemoStatsCommand request, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return Error.Failure("Stats.StorageNotConfigured", "Magazyn plików nie jest skonfigurowany, więc nie ma z czego przeliczyć.");
		}

		var analyses = await dbContext.MatchDemoAnalyses.AsNoTracking().OrderBy(a => a.CreatedAtUtc).ToListAsync(cancellationToken);
		var changes = new List<RecalculatedStatDto>();
		var skipped = new List<SkippedRecalculationDto>();

		foreach (var analysis in analyses)
		{
			await RecalculateMatchAsync(analysis, request.Apply, changes, skipped, cancellationToken);
		}

		if (request.Apply && changes.Count > 0)
		{
			await realtimeNotifier.NotifyAsync("stats", cancellationToken);
			await realtimeNotifier.NotifyAsync("dashboard", cancellationToken);
		}

		var listed = changes.Select(c => c.MatchResultId).Concat(skipped.Select(s => s.MatchResultId)).ToHashSet();
		var matches = await dbContext.MatchResults.AsNoTracking()
			.Where(m => listed.Contains(m.Id))
			.OrderByDescending(m => m.PlayedAtUtc)
			.Select(m => new RecalculatedMatchDto(m.Id, m.Opponent, m.PlayedAtUtc))
			.ToListAsync(cancellationToken);

		return new RecalculateDemoStatsDto(request.Apply, analyses.Count, changes, skipped, matches);
	}

	#endregion

	#region Private Methods

	private async Task RecalculateMatchAsync(
		MatchDemoAnalysis analysis,
		bool apply,
		List<RecalculatedStatDto> changes,
		List<SkippedRecalculationDto> skipped,
		CancellationToken cancellationToken)
	{
		var matchId = analysis.MatchResultId;
		var rows = await dbContext.PlayerMatchStats
			.Where(s => s.MatchResultId == matchId && s.KastPercentage != null)
			.ToListAsync(cancellationToken);
		if (rows.Count == 0)
		{
			return;
		}

		DemoTimeline timeline;
		try
		{
			var stored = await MatchTimelineStorage.LoadAsync(fileStorage, analysis.ObjectKey, cancellationToken);
			if (stored.ParserVersion < FirstParserVersionWithKills || stored.Timeline.Stats is null)
			{
				skipped.Add(new SkippedRecalculationDto(matchId, null, "Zapisana oś czasu jest za stara."));
				return;
			}

			timeline = stored.Timeline;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Nie udało się wczytać osi czasu meczu {MatchResultId}", matchId);
			skipped.Add(new SkippedRecalculationDto(matchId, null, "Nie udało się wczytać osi czasu."));
			return;
		}

		var changedBefore = changes.Count;
		await RecalculateRowsAsync(rows, timeline, apply, changes, skipped, cancellationToken);

		if (apply && changes.Count > changedBefore)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			await PlayerMetricStore.RecomputeAsync(dbContext, fileStorage, logger, matchId, analysis.ExcludedSteamIds, cancellationToken);
			await realtimeNotifier.NotifyAsync($"match-stats:{matchId}", cancellationToken);
		}
	}

	private async Task RecalculateRowsAsync(
		List<PlayerMatchStat> rows,
		DemoTimeline timeline,
		bool apply,
		List<RecalculatedStatDto> changes,
		List<SkippedRecalculationDto> skipped,
		CancellationToken cancellationToken)
	{
		var stats = timeline.Stats!;
		var userIds = rows.Where(r => r.UserId != null).Select(r => r.UserId!.Value).ToList();
		var users = await dbContext.Users
			.Where(u => userIds.Contains(u.Id))
			.Select(u => new { u.Id, u.SteamId64, u.DisplayName, u.InGameNickname })
			.ToListAsync(cancellationToken);
		var names = users.ToDictionary(u => u.Id, u => u.InGameNickname ?? u.DisplayName);
		var steamIds = users
			.Where(u => long.TryParse(u.SteamId64, out _))
			.ToDictionary(u => u.Id, u => long.Parse(u.SteamId64!));
		var totals = DemoCombatTotals.Compute(timeline.Rounds, timeline.Kills);

		foreach (var row in rows)
		{
			var name = row.UserId is { } userId && names.TryGetValue(userId, out var known) ? known : row.DemoPlayerName ?? "Nieznany gracz";
			var player = DeathPositionRefresher.FindPlayer(row, steamIds, stats.Players);
			if (player is null || stats.RoundsPlayed <= 0 || !totals.TryGetValue(player.SteamId64, out var combat))
			{
				skipped.Add(new SkippedRecalculationDto(row.MatchResultId, row.Id, "Nie znaleziono tego gracza w osi czasu.", name));
				continue;
			}

			var recounted = player with
			{
				Kills = combat.Kills,
				Deaths = combat.Deaths,
				Assists = combat.Assists,
				Headshots = combat.Headshots,
				EntryKills = combat.EntryKills,
				EntryDeaths = combat.EntryDeaths,
				KastRounds = combat.KastRounds,
				FlashAssists = combat.FlashAssists,
				MultiKillRounds = combat.MultiKillRounds
			};
			var computed = PlayerStatCalculator.Compute(recounted, stats.RoundsPlayed);
			if (Math.Abs(computed.Adr - row.Adr) > AdrTolerance)
			{
				skipped.Add(new SkippedRecalculationDto(row.MatchResultId, row.Id, "ADR nie zgadza się z demką (inna demka albo poprawka ręczna).", name));
				continue;
			}

			if (IsUnchanged(row, recounted, computed))
			{
				continue;
			}

			changes.Add(new RecalculatedStatDto(
				row.MatchResultId, row.Id, row.KastPercentage, computed.KastPercentage, row.Rating, computed.Rating,
				row.Kills, recounted.Kills, row.Deaths, recounted.Deaths, row.Assists, recounted.Assists,
				row.EntryKills, recounted.EntryKills, row.EntryDeaths, recounted.EntryDeaths, name));

			if (apply)
			{
				DemoStatWriter.WriteNumbers(row, recounted, computed);
			}
		}
	}

	private static bool IsUnchanged(PlayerMatchStat row, DemoPlayerStats player, PlayerStatCalculator.ComputedStats computed) =>
		row.Kills == player.Kills
		&& row.Deaths == player.Deaths
		&& row.Assists == player.Assists
		&& row.EntryKills == player.EntryKills
		&& row.EntryDeaths == player.EntryDeaths
		&& row.KastPercentage == computed.KastPercentage
		&& row.Rating == computed.Rating;

	#endregion
}
