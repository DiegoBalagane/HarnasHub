#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// Metrics 17 to 19: kill-death balance by buy, and damage per round.
internal static class EconomyMetrics
{
	#region Public Methods

	public static void Apply(MetricTally tally, DemoTimeline timeline, IReadOnlyList<RoundFacts> rounds)
	{
		var economy = timeline.Economy.ToDictionary(e => e.RoundNumber);
		var damage = timeline.Damage.ToLookup(d => (d.RoundNumber, d.SteamId64), d => d.Damage);

		foreach (var round in rounds)
		{
			var number = round.Round.Number;
			economy.TryGetValue(number, out var loadouts);

			foreach (var player in round.Ours)
			{
				var side = round.Side(player);
				tally.Add(player, side, PlayerMetricId.Adr, damage[(number, player)].Sum());

				if (loadouts?.Players.FirstOrDefault(p => p.SteamId64 == player) is not { } own)
				{
					continue;
				}

				var balance = round.EnemyKills.Count(k => k.Killer!.SteamId64 == player) - (round.DeathOf(player) is null ? 0 : 1);

				var team = loadouts.Players.Where(p => p.Side == side).ToList();
				if (team.Count > 0 && BuyTypeClassifier.Classify(number, team.Sum(p => p.EquipmentValue), team.Count) == BuyType.Full)
				{
					tally.Add(player, side, PlayerMetricId.FullBuyDifferential, balance);
				}

				if (own.PrimaryWeapon == "awp")
				{
					tally.Add(player, side, PlayerMetricId.AwpDifferential, balance);
				}
			}
		}
	}

	#endregion
}
