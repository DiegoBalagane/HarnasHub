#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// Metrics 4, 5 and 12: where players stood when somebody died.
internal static class PositionMetrics
{
	#region Public Methods

	public static void Apply(MetricTally tally, RoundFacts round, MapName? map)
	{
		for (var i = 0; i < round.Kills.Count; i++)
		{
			var death = round.Kills[i];
			if (!RoundFacts.IsEnemyKill(death))
			{
				continue;
			}

			var victim = death.Victim.SteamId64;
			foreach (var player in round.Ours)
			{
				var side = round.Side(player);
				if (player == victim)
				{
					Isolation(tally, round, i, player);
					Zone(tally, death, player, side, map);
				}
				else if (round.Played(victim) && side == round.Side(victim) && round.AliveAt(player, i))
				{
					Opportunity(tally, round, death, player);
				}
			}
		}
	}

	// Whether nobody was close enough to trade this death; null when that cannot be told. A death with a living teammate
	// whose position is unknown is skipped unless another one was demonstrably close.
	public static bool? IsAlone(RoundFacts round, int killIndex, long player)
	{
		var death = round.Kills[killIndex];
		if (death.Victim.Position is not { } position)
		{
			return null;
		}

		var mates = round.Members(round.Side(player))
			.Where(id => id != player && round.AliveAt(id, killIndex))
			.Select(id => round.Sample(id, death.SecondsIntoRound))
			.ToList();

		var close = mates.Any(s => s is not null && IsClose(position, s));
		return close || mates.All(s => s is not null) ? !close : null;
	}

	#endregion

	#region Private Methods

	private static bool IsClose(DemoPosition victim, DemoTrackSample teammate)
	{
		var dx = victim.WorldX - teammate.WorldX;
		var dy = victim.WorldY - teammate.WorldY;

		return dx * dx + dy * dy <= PlayerMetricRules.SupportRadius * PlayerMetricRules.SupportRadius
			&& Math.Abs(victim.WorldZ - teammate.WorldZ) <= PlayerMetricRules.SupportHeight;
	}

	private static void Opportunity(MetricTally tally, RoundFacts round, DemoKill death, long player)
	{
		if (death.Victim.Position is not { } position
			|| round.Sample(player, death.SecondsIntoRound) is not { } sample
			|| !IsClose(position, sample))
		{
			return;
		}

		var avenged = TradeAnalyzer.FindAvenger(round.EnemyKills, death)?.Killer!.SteamId64 == player;
		tally.Add(player, round.Side(player), PlayerMetricId.TradeOpportunitiesUsed, avenged ? 1 : 0);
	}

	private static void Isolation(MetricTally tally, RoundFacts round, int killIndex, long player)
	{
		if (IsAlone(round, killIndex, player) is { } alone)
		{
			tally.Add(player, round.Side(player), PlayerMetricId.IsolatedDeaths, alone ? 1 : 0);
		}
	}

	private static void Zone(MetricTally tally, DemoKill death, long player, MapSide side, MapName? map)
	{
		if (death.Victim.Position is { RadarX: not null, RadarY: not null } position)
		{
			var zone = MapZones.Find(map, position.RadarX, position.RadarY)?.Name;
			tally.AddDeathZone(player, side, map?.ToString(), zone);
		}
	}

	#endregion
}
