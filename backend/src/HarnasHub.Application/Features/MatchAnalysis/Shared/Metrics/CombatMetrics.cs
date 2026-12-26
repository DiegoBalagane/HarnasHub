#region Usings

using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// Metrics 1, 2, 3, 6, 7 and 9: what follows from the round's kill list alone.
internal static class CombatMetrics
{
	#region Public Methods

	public static void Apply(MetricTally tally, RoundFacts round)
	{
		var opening = round.EnemyKills.FirstOrDefault(k => k.IsOpening);

		foreach (var player in round.Ours)
		{
			var side = round.Side(player);
			var wonOpening = opening?.Killer!.SteamId64 == player;
			var inOpening = wonOpening || opening?.Victim.SteamId64 == player;
			if (inOpening)
			{
				tally.Add(player, side, PlayerMetricId.OpeningSuccess, wonOpening ? 1 : 0);
			}

			tally.Add(player, side, PlayerMetricId.OpeningInvolvement, inOpening ? 1 : 0);

			var death = round.DeathOf(player);
			if (death is not null && DemoCombatTotals.IsIgnoredDeath(death, round.Round))
			{
				death = null;
			}

			var enemyDeath = death is not null && RoundFacts.IsEnemyKill(death);
			var traded = enemyDeath && TradeAnalyzer.FindAvenger(round.EnemyKills, death!) is not null;
			if (enemyDeath)
			{
				tally.Add(player, side, PlayerMetricId.TradedDeaths, traded ? 1 : 0);
			}

			var contributed = death is null || traded
				|| round.EnemyKills.Any(k => k.Killer!.SteamId64 == player)
				|| round.Kills.Any(k => k.Assister?.SteamId64 == player && DemoCombatTotals.CountsAsAssist(k));
			tally.Add(player, side, PlayerMetricId.Kast, contributed ? 1 : 0);

			var early = death is not null && death.SecondsIntoRound <= PlayerMetricRules.EarlyDeathSeconds;
			tally.Add(player, side, PlayerMetricId.EarlyDeaths, early ? 1 : 0);
		}
	}

	public static void ApplyClutches(MetricTally tally, AnalysisContext context, IReadOnlyList<RoundFacts> rounds)
	{
		var byNumber = rounds.ToDictionary(r => r.Round.Number);

		foreach (var clutch in ClutchAnalyzer.Analyze(context).Clutches.Where(c => c.IsOurs))
		{
			var round = byNumber[clutch.RoundNumber];
			var player = long.Parse(clutch.SteamId64);
			if (round.Round.WinnerSide is null || !round.Played(player))
			{
				continue;
			}

			var variant = clutch.Versus >= 3 ? "1v3+" : $"1v{clutch.Versus}";
			tally.Add(player, round.Side(player), PlayerMetricId.Clutches, clutch.Won ? 1 : 0, variant: variant);
		}
	}

	#endregion
}
