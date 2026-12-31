#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

// Grenades of a full buy, their damage, and what flies into the bombsite with the entry.
public static partial class TeamStatCalculator
{
	#region Private Fields

	private static readonly (string Measure, DemoGrenadeType[] Types)[] EntryGrenades =
	[
		(TeamMeasures.EntrySmokes, [DemoGrenadeType.Smoke]),
		(TeamMeasures.EntryFlashes, [DemoGrenadeType.Flash]),
		(TeamMeasures.EntryFire, [DemoGrenadeType.Molotov, DemoGrenadeType.Incendiary]),
		(TeamMeasures.EntryHe, [DemoGrenadeType.HighExplosive])
	];

	#endregion

	#region Private Methods

	private static void Utility(RoundScope round, DemoTimeline timeline)
	{
		var ours = round.Grenades.Where(g => g.ThrowerSteamId64 is { } id && round.IsMember(id)).ToList();
		if (round.Buy == BuyType.Full)
		{
			round.Add(TeamMeasures.NadesFullBuy, ours.Count);
		}

		if (timeline.UtilityHits is { } hits)
		{
			round.Add(TeamMeasures.NadeDamage, hits
				.Where(h => h.RoundNumber == round.Number && !h.IsTeamHit && round.IsMember(h.ThrowerSteamId64))
				.Sum(h => h.Damage));
		}

		Entry(round, ours);
	}

	private static void Entry(RoundScope round, List<DemoGrenade> ours)
	{
		if (round.Side != MapSide.T
			|| round.Facts.Round.BombPlant is not { Position: { } site } plant
			|| SiteEntry.Find(round.Facts, plant) is not { } entry)
		{
			return;
		}

		round.Add(TeamMeasures.EntryTime, entry);

		var execute = ours
			.Where(g => g.SecondsIntoRound >= entry - BestPlaysRules.ExecuteLeadSeconds
				&& g.SecondsIntoRound <= entry + BestPlaysRules.ExecuteTailSeconds
				&& g.Landing is { } landing && SiteEntry.Within(landing.WorldX, landing.WorldY, landing.WorldZ, site, BestPlaysRules.NearSiteRadius))
			.ToList();
		foreach (var (measure, types) in EntryGrenades)
		{
			round.Add(measure, execute.Count(g => types.Contains(g.Type)));
		}
	}

	#endregion
}
