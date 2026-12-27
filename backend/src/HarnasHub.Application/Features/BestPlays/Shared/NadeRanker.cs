#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Finds the repeated grenades whose rounds went better than after an average throw.</summary>
public static class NadeRanker
{
	#region Public Methods

	/// <summary>The best <paramref name="count"/> groups. <paramref name="rounds"/> must be in an order that depends only
	/// on the data.</summary>
	public static List<BestNadeDto> Rank(
		IReadOnlyList<SideRound> rounds, IRoundChance chance, MapName map, MapSide side, PlaySource source, int count)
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
			.Select(group => Evaluate(group, phaseMeans, map, source))
			.OfType<(double Score, BestNadeDto Nade)>()
			.OrderByDescending(x => x.Score)
			.ThenByDescending(x => x.Nade.Rounds)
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
		List<ScoredThrow> group, Dictionary<int, double> phaseMeans, MapName map, PlaySource source)
	{
		// A group counts once per round: the first throw.
		var firsts = group
			.GroupBy(s => (s.Round.MatchKey, s.Round.Number))
			.OrderBy(g => g.Key.MatchKey, StringComparer.Ordinal)
			.ThenBy(g => g.Key.Number)
			.Select(g => g.MinBy(s => (s.Throw.Second, s.Throw.Id))!)
			.ToList();
		var series = firsts.Select(s => s.Round.SeriesKey).Distinct().Count();
		var enough = source == PlaySource.Pro
			? firsts.Count >= BestPlaysRules.ProNadeRounds && series >= BestPlaysRules.ProSeries
			: firsts.Count >= BestPlaysRules.OwnNadeRounds
				&& firsts.Select(s => s.Round.MatchKey).Distinct().Count() >= BestPlaysRules.OwnMatches;
		if (!enough)
		{
			return null;
		}

		var estimate = Uncertainty.Estimate(firsts
			.Select(s => (s.Round.SeriesKey, s.Change - phaseMeans[TableChance.Phase(s.Throw.Second)]))
			.ToList());
		var score = Uncertainty.Shrink(firsts.Count, estimate.Value, BestPlaysRules.NadeShrinkage);
		if (score <= 0d)
		{
			return null;
		}

		var thrown = ThrowSelection.Representative(firsts.Select(s => s.Throw).ToList());
		var lineup = ThrowSelection.Lineup(thrown.Lineup);
		var fromZone = PlayTexts.Zone(map, thrown.From.RadarX, thrown.From.RadarY);
		var landZone = PlayTexts.Zone(map, thrown.Land.RadarX, thrown.Land.RadarY);
		var second = ThrowSelection.Median(firsts.Select(s => s.Throw.Second));

		return (score, new BestNadeDto(
			0,
			thrown.Type,
			PlayTexts.NadeTitle(thrown.Type, fromZone, landZone, second),
			PlayTexts.NadeDescription(source, firsts.Count, series, estimate.Value, lineup),
			thrown.From.RadarX,
			thrown.From.RadarY,
			thrown.Land.RadarX,
			thrown.Land.RadarY,
			fromZone,
			landZone,
			second,
			firsts.Count,
			series,
			estimate,
			firsts.Average(s => s.Round.Won ? 1d : 0d),
			firsts.Average(s => s.Before),
			firsts.Average(s => (double?)s.Throw.EnemiesBlinded),
			firsts.Average(s => (double?)s.Throw.TeammatesBlinded),
			firsts.Average(s => (double?)s.Throw.Damage),
			Uncertainty.Label(firsts.Count, series, estimate),
			lineup,
			null));
	}

	#endregion

	#region Private Types

	private sealed record ScoredThrow(SideRound Round, PlayThrow Throw, double Before, double Change);

	#endregion
}
