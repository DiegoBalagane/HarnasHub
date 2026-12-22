#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// Metrics 8, 10 and 11: man advantage and rounds after the bomb plant.
internal static class ObjectiveMetrics
{
	#region Public Methods

	public static void Apply(MetricTally tally, RoundFacts round)
	{
		Advantage(tally, round);
		AfterPlant(tally, round);
	}

	#endregion

	#region Private Methods

	// A situation starts each time a team goes from not outnumbering the enemy to outnumbering them.
	private static void Advantage(MetricTally tally, RoundFacts round)
	{
		foreach (var side in new[] { MapSide.T, MapSide.CT })
		{
			var own = round.Members(side).ToHashSet();
			var enemies = round.Members(side == MapSide.T ? MapSide.CT : MapSide.T).ToHashSet();

			for (var i = 0; i < round.Kills.Count; i++)
			{
				var kill = round.Kills[i];
				var hadAdvantage = own.Count > enemies.Count;
				own.Remove(kill.Victim.SteamId64);
				enemies.Remove(kill.Victim.SteamId64);
				if (hadAdvantage || own.Count <= enemies.Count)
				{
					continue;
				}

				foreach (var player in round.Ours.Where(own.Contains))
				{
					var death = round.DeathOf(player);
					var died = death is not null && death.SecondsIntoRound - kill.SecondsIntoRound <= PlayerMetricRules.AdvantageWindowSeconds;
					tally.Add(player, side, PlayerMetricId.DeathsAfterAdvantage, died ? 1 : 0);
				}
			}
		}
	}

	private static void AfterPlant(MetricTally tally, RoundFacts round)
	{
		if (round.Round.BombPlant is not { } plant || round.Round.WinnerSide is not { } winner)
		{
			return;
		}

		foreach (var player in round.Ours)
		{
			if (round.DeathOf(player) is { } death && death.SecondsIntoRound < plant.SecondsIntoRound)
			{
				continue;
			}

			var side = round.Side(player);
			var id = side == MapSide.T ? PlayerMetricId.PostPlant : PlayerMetricId.Retake;
			tally.Add(player, side, id, winner == side ? 1 : 0);
		}
	}

	#endregion
}
