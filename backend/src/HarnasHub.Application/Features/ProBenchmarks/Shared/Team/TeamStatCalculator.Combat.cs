#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

// The opening duel and our deaths.
public static partial class TeamStatCalculator
{
	#region Private Fields

	private const int HeldGrenades = 2;

	#endregion

	#region Private Methods

	private static void Combat(RoundScope round)
	{
		Opening(round);
		Deaths(round);

		if (round.Side == MapSide.T
			&& round.Facts.EnemyKills.FirstOrDefault(k => !round.IsMember(k.Victim.SteamId64)) is { } contact)
		{
			round.Add(TeamMeasures.FirstContact, contact.SecondsIntoRound);
		}
	}

	private static void Opening(RoundScope round)
	{
		if (round.Facts.EnemyKills.FirstOrDefault(k => k.IsOpening) is not { } opening)
		{
			return;
		}

		var ours = round.IsMember(opening.Killer!.SteamId64);
		if (!ours && !round.IsMember(opening.Victim.SteamId64))
		{
			return;
		}

		round.Add(TeamMeasures.Openings, ours);
		round.Add(ours ? TeamMeasures.Advantage : TeamMeasures.Comeback, round.Won);
	}

	private static void Deaths(RoundScope round)
	{
		var facts = round.Facts;
		for (var i = 0; i < facts.Kills.Count; i++)
		{
			var death = facts.Kills[i];
			var victim = death.Victim.SteamId64;
			if (!RoundFacts.IsEnemyKill(death) || !round.IsMember(victim))
			{
				continue;
			}

			round.Add(TeamMeasures.Traded, TradeAnalyzer.FindAvenger(facts.EnemyKills, death) is not null);
			if (PositionMetrics.IsAlone(facts, i, victim) is { } alone)
			{
				round.Add(TeamMeasures.Alone, alone);
			}

			if (round.Buy == BuyType.Full && death.VictimGrenades is { } held)
			{
				round.Add(TeamMeasures.UnusedNades, held.Count >= HeldGrenades);
			}
		}
	}

	#endregion
}
