#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Finds the grenades that are thrown the same way again and again, do something and whose rounds went better
/// than after an average throw. In pistol, eco and force rounds the most thrown ones are shown, whatever came of
/// them.</summary>
public static class NadeRanker
{
	#region Public Methods

	/// <summary>The best <paramref name="count"/> groups. <paramref name="rounds"/> must be in an order that depends only
	/// on the data.</summary>
	public static List<BestNadeDto> Rank(
		IReadOnlyList<SideRound> rounds,
		MapLayout layout,
		IRoundChance chance,
		MapSide side,
		int count,
		RoundKind kind = RoundKind.Any)
	{
		if (count == 0)
		{
			return [];
		}

		var scored = rounds
			.SelectMany(round => round.Throws.Select(t => Score(round, t, chance, side)))
			.ToList();
		if (scored.Count == 0)
		{
			return [];
		}

		var phaseMeans = scored
			.GroupBy(s => TableChance.Phase(s.Throw.Second))
			.ToDictionary(g => g.Key, g => g.Average(s => s.Change));

		return scored
			.GroupBy(s => s.Throw.Type)
			.OrderBy(g => g.Key)
			.SelectMany(type => SpotClusterer
				.Cluster(type.ToList(), s => s.Throw.Land, BestPlaysRules.SpotRadius, BestPlaysRules.SpotHeight)
				.SelectMany(landing => SpotClusterer.Cluster(landing, s => s.Throw.From, BestPlaysRules.SpotRadius, BestPlaysRules.SpotHeight)))
			.Select(group => Evaluate(group, phaseMeans, layout, side, kind.ByFrequency(), rounds.Count))
			.OfType<(double Score, BestNadeDto Nade)>()
			.OrderByDescending(x => x.Score)
			.ThenByDescending(x => x.Nade.Rounds)
			.ThenByDescending(x => x.Nade.Series)
			.ThenByDescending(x => x.Nade.WinRate)
			.ThenBy(x => x.Nade.Type)
			.ThenBy(x => x.Nade.LandX)
			.ThenBy(x => x.Nade.LandY)
			.Take(count)
			.Select((x, i) => x.Nade with { Id = i + 1 })
			.ToList();
	}

	#endregion

	#region Private Methods

	private static ScoredThrow Score(SideRound round, PlayThrow thrown, IRoundChance chance, MapSide side)
	{
		var before = chance.For(side, thrown.Before, round.SeriesKey);
		var after = thrown.After is { } state ? chance.For(side, state, round.SeriesKey) : round.Won ? 1d : 0d;
		return new ScoredThrow(round, thrown, before, after - before);
	}

	private static (double Score, BestNadeDto Nade)? Evaluate(
		List<ScoredThrow> group,
		Dictionary<int, double> phaseMeans,
		MapLayout layout,
		MapSide side,
		bool byFrequency,
		int kindRounds)
	{
		// A group counts once per round: the first throw.
		var firsts = group
			.GroupBy(s => (s.Round.MatchKey, s.Round.Number))
			.OrderBy(g => g.Key.MatchKey, StringComparer.Ordinal)
			.ThenBy(g => g.Key.Number)
			.Select(g => g.MinBy(s => (s.Throw.Second, s.Throw.Id))!)
			.ToList();
		var series = firsts.Select(s => s.Round.SeriesKey).Distinct().Count();
		if (byFrequency
			? firsts.Count < BestPlaysRules.FrequentNadeRounds
			: firsts.Count < BestPlaysRules.ProNadeRounds || series < BestPlaysRules.ProSeries)
		{
			return null;
		}

		// A place many throw at from many angles cannot be learned; one lineup can.
		var throws = firsts.Select(s => s.Throw).ToList();
		var repeated = ThrowSelection.SameLineup(throws);
		if (repeated.Count == 0
			|| repeated.Count < throws.Count(t => t.Lineup is not null) * BestPlaysRules.SameLineupShare
			|| !Works(throws, layout, byFrequency))
		{
			return null;
		}

		var estimate = Uncertainty.Estimate(firsts
			.Select(s => (s.Round.SeriesKey, s.Change - phaseMeans[TableChance.Phase(s.Throw.Second)]))
			.ToList());
		// How often it is thrown is the whole score of a cheap round.
		var score = byFrequency ? firsts.Count : Uncertainty.Shrink(firsts.Count, estimate.Value, BestPlaysRules.NadeShrinkage);
		if (score <= 0d)
		{
			return null;
		}

		var thrown = ThrowSelection.Representative(repeated);
		var second = ThrowSelection.Median(firsts.Select(s => s.Throw.Second));

		return (score, new BestNadeDto(
			0,
			thrown.Type,
			PlayTexts.NadeTitle(thrown.Type, layout, thrown.From, thrown.Land),
			Purpose(thrown, layout, side),
			thrown.From.RadarX,
			thrown.From.RadarY,
			thrown.Land.RadarX,
			thrown.Land.RadarY,
			layout.Zone(thrown.From)?.Name,
			layout.Zone(thrown.Land)?.Name,
			second,
			firsts.Count,
			series,
			estimate,
			firsts.Average(s => s.Round.Won ? 1d : 0d),
			firsts.Average(s => s.Before),
			firsts.Average(s => (double?)s.Throw.EnemiesBlinded),
			firsts.Average(s => (double?)s.Throw.TeammatesBlinded),
			firsts.Average(s => (double?)s.Throw.Damage),
			byFrequency ? Uncertainty.FrequencyLabel(firsts.Count, kindRounds) : Uncertainty.Label(firsts.Count, series, estimate),
			ThrowSelection.Lineup(thrown),
			null)
		{
			Wins = firsts.Count(s => s.Round.Won),
			TotalRounds = kindRounds
		});
	}

	// A smoke works by being there; anything else has to blind, burn or hit somebody.
	private static bool Works(IReadOnlyList<PlayThrow> throws, MapLayout layout, bool cheap) => throws[0].Type switch
	{
		GrenadeType.Flash => throws.Average(t => (double?)t.EnemiesBlinded)
			>= (cheap ? BestPlaysRules.FrequentNadeBlinded : BestPlaysRules.NadeBlinded),
		GrenadeType.Frag => throws.Average(t => (double?)t.Damage)
			>= (cheap ? BestPlaysRules.FrequentNadeFragDamage : BestPlaysRules.NadeFragDamage),
		GrenadeType.Molotov => throws.Average(t => (double?)t.Damage)
				>= (cheap ? BestPlaysRules.FrequentNadeFireDamage : BestPlaysRules.NadeFireDamage)
			|| layout.OnMid(throws[0].Land)
			|| layout.NearSite(throws[0].Land, DemoBombSite.A)
			|| layout.NearSite(throws[0].Land, DemoBombSite.B),
		_ => true
	};

	private static string Purpose(PlayThrow thrown, MapLayout layout, MapSide side)
	{
		var site = layout.NearSite(thrown.Land, DemoBombSite.A) ? DemoBombSite.A
			: layout.NearSite(thrown.Land, DemoBombSite.B) ? DemoBombSite.B
			: (DemoBombSite?)null;
		var moment = side == MapSide.CT ? ThrowMoment.Defence
			: layout.OnMid(thrown.Land) ? ThrowMoment.MidControl
			: site is not null ? ThrowMoment.Entry
			: ThrowMoment.Other;
		return ThrowPurpose.Describe(thrown.Type, side, thrown.Land, layout, moment, site, null, null);
	}

	#endregion

	#region Private Types

	private sealed record ScoredThrow(SideRound Round, PlayThrow Throw, double Before, double Change);

	#endregion
}
