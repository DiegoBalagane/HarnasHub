#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Finds the grenade sets that repeat together and whose rounds were won more often than their start promised.</summary>
public static class TacticRanker
{
	#region Public Methods

	/// <summary>The best <paramref name="count"/> tactics, none sharing more than half of its rounds with a better one.
	/// <paramref name="rounds"/> must be in an order that depends only on the data.</summary>
	public static List<BestTacticDto> Rank(
		IReadOnlyList<SideRound> rounds, IRoundChance chance, MapName map, MapSide side, PlaySource source, int count)
	{
		if (count == 0)
		{
			return [];
		}

		var played = rounds.Where(r => r.Window is not null).ToList();
		var (spots, items) = Spots(played);
		var minRounds = source == PlaySource.Pro ? BestPlaysRules.ProTacticRounds : BestPlaysRules.OwnTacticRounds;
		var minGrenades = side == MapSide.T ? BestPlaysRules.TerroristMinGrenades : BestPlaysRules.CounterTerroristMinGrenades;

		var candidates = ClosedSetMiner.Mine(items, minRounds, minGrenades)
			.Select(set => Trim(set.Items, set.Rows, items, spots))
			.DistinctBy(set => string.Join(',', set.Items))
			.Select(set => Evaluate(set.Items, set.Rows.Select(i => played[i]).ToList(), set.Rows, chance, side, source))
			.OfType<Candidate>()
			.OrderByDescending(c => c.Score)
			.ThenByDescending(c => c.Rows.Count)
			.ThenBy(c => string.Join(',', c.Items), StringComparer.Ordinal);

		var chosen = new List<BestTacticDto>();
		var taken = new List<HashSet<int>>();
		foreach (var candidate in candidates)
		{
			if (chosen.Count == count)
			{
				break;
			}

			var rows = candidate.Rows.ToHashSet();
			if (taken.Any(other => other.Count(rows.Contains) * 2 > Math.Min(other.Count, rows.Count)))
			{
				continue;
			}

			var positions = TacticBuilder.Positions(candidate.Rounds, map);
			if (side == MapSide.CT && positions.Count < BestPlaysRules.CounterTerroristMinPositions)
			{
				continue;
			}

			taken.Add(rows);
			chosen.Add(TacticBuilder.Build(chosen.Count + 1, candidate, spots, positions, map, side, source));
		}

		return chosen;
	}

	#endregion

	#region Private Methods

	// A spot is a landing place of one grenade type; each round holds a spot at most once.
	private static (List<Dictionary<int, PlayThrow>> Spots, List<IReadOnlySet<int>> Items) Spots(List<SideRound> rounds)
	{
		var spots = new List<Dictionary<int, PlayThrow>>();
		var items = rounds.Select(_ => new HashSet<int>()).ToList();

		var thrown = rounds.SelectMany((round, index) => round.Window!.Throws.Select(t => (Row: index, Throw: t)));
		foreach (var type in thrown.GroupBy(x => x.Throw.Type).OrderBy(g => g.Key))
		{
			foreach (var cluster in SpotClusterer.Cluster(type.ToList(), x => x.Throw.Land, BestPlaysRules.SpotRadius, BestPlaysRules.SpotHeight))
			{
				var byRow = cluster
					.GroupBy(x => x.Row)
					.ToDictionary(g => g.Key, g => g.Select(x => x.Throw).MinBy(t => (t.Second, t.Id))!);
				foreach (var row in byRow.Keys)
				{
					items[row].Add(spots.Count);
				}

				spots.Add(byRow);
			}
		}

		return (spots, items.ToList<IReadOnlySet<int>>());
	}

	// An oversized set keeps its most common spots; its rounds are then all rounds holding those.
	private static (List<int> Items, List<int> Rows) Trim(
		List<int> set, List<int> rows, List<IReadOnlySet<int>> items, List<Dictionary<int, PlayThrow>> spots)
	{
		if (set.Count <= BestPlaysRules.MaxSetGrenades)
		{
			return (set, rows);
		}

		var kept = set
			.OrderByDescending(i => spots[i].Count)
			.ThenBy(i => i)
			.Take(BestPlaysRules.MaxSetGrenades)
			.Order()
			.ToList();
		return (kept, Enumerable.Range(0, items.Count).Where(r => kept.All(items[r].Contains)).ToList());
	}

	private static Candidate? Evaluate(
		List<int> items, List<SideRound> rounds, List<int> rows, IRoundChance chance, MapSide side, PlaySource source)
	{
		var series = rounds.Select(r => r.SeriesKey).Distinct().Count();
		var enough = source == PlaySource.Pro
			? series >= BestPlaysRules.ProSeries
			: rounds.Select(r => r.MatchKey).Distinct().Count() >= BestPlaysRules.OwnMatches;
		if (!enough)
		{
			return null;
		}

		var values = rounds
			.Select(r => (r.SeriesKey, Won: r.Won ? 1d : 0d, Expected: chance.For(side, r.Window!.Start, r.SeriesKey)))
			.ToList();
		var estimate = Uncertainty.Estimate(values.Select(v => (v.SeriesKey, v.Won - v.Expected)).ToList());
		var score = Uncertainty.Shrink(rounds.Count, estimate.Value, BestPlaysRules.TacticShrinkage);

		return score <= 0d
			? null
			: new Candidate(items, rows, rounds, series, score, values.Average(v => v.Won), values.Average(v => v.Expected), estimate);
	}

	#endregion
}
