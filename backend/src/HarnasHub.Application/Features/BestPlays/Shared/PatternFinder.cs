#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>How often a grenade of the shown round was thrown in the rounds of its pattern and what it did on average.</summary>
public record ThrowRepetition(double Share, double? Blinded, double? Damage);

/// <summary>Rounds played the same way. <paramref name="Models"/> are the won ones, the best to show first;
/// <paramref name="Difference"/> is how much more often they were won than their start promised, null for an example.</summary>
public record RoundPattern(
	IReadOnlyList<RoundOutline> Rounds, IReadOnlyList<RoundOutline> Models, int Series, double ExpectedWinRate, EstimateDto? Difference)
{
	#region Public Properties

	/// <summary>Chosen by how often it is played (pistol, eco, force), not by what it won.</summary>
	public bool ByFrequency { get; init; }

	/// <summary>Whether this is a single round shown because too little repeats.</summary>
	public bool IsExample => Difference is null && !ByFrequency;

	#endregion

	#region Public Methods

	/// <summary>Repetition of every grenade of <paramref name="model"/> by its id; empty for an example.</summary>
	public IReadOnlyDictionary<int, ThrowRepetition> Repetitions(RoundOutline model)
	{
		if (IsExample)
		{
			return new Dictionary<int, ThrowRepetition>();
		}

		var result = new Dictionary<int, ThrowRepetition>();
		foreach (var cluster in PatternFinder.ThrowClusters(Rounds))
		{
			var thrownIn = cluster.Select(x => x.Index).Distinct().Count();
			// In a group of two or three, one round alone would already be a large share; it repeats nothing.
			if (ByFrequency && thrownIn < 2)
			{
				continue;
			}

			var share = (double)thrownIn / Rounds.Count;
			var repetition = new ThrowRepetition(
				share, cluster.Average(x => (double?)x.Throw.EnemiesBlinded), cluster.Average(x => (double?)x.Throw.Damage));
			foreach (var (index, thrown) in cluster)
			{
				if (ReferenceEquals(Rounds[index].Round, model.Round))
				{
					result[thrown.Id] = repetition;
				}
			}
		}

		return result;
	}

	#endregion
}

/// <summary>Finds the ways of playing that repeat and were won more often than expected.</summary>
public static class PatternFinder
{
	#region Public Methods

	/// <summary>Repeated patterns, the best first, then kinds of rounds only good for an example, the most common first.
	/// <paramref name="outlines"/> must be in an order that depends only on the data.</summary>
	public static List<RoundPattern> Find(IReadOnlyList<RoundOutline> outlines, IRoundChance chance, MapSide side)
	{
		var kinds = outlines.GroupBy(o => Kind(o, side)).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.ToList()).ToList();
		var big = kinds.Where(k => k.Count >= BestPlaysRules.ProTacticRounds).ToList();
		var merged = kinds
			.Where(k => k.Count < BestPlaysRules.ProTacticRounds)
			.SelectMany(k => k)
			.GroupBy(o => o.Phases.Site)
			.OrderBy(g => g.Key)
			.Select(g => g.ToList());

		var found = big.Concat(merged)
			.SelectMany(group => Patterns(group, chance, side))
			.OrderByDescending(p => Uncertainty.Shrink(p.Rounds.Count, p.Difference!.Value, BestPlaysRules.TacticShrinkage))
			.ThenByDescending(p => p.Rounds.Count)
			.ThenBy(p => p.Models[0].Round.MatchKey, StringComparer.Ordinal)
			.ThenBy(p => p.Models[0].Round.Number)
			.ToList();

		// An example of a kind that already has a pattern would show nearly the same again.
		var shown = found.Select(p => Kind(p.Models[0], side)).ToHashSet(StringComparer.Ordinal);
		var examples = kinds
			.Where(k => k.Count >= BestPlaysRules.ExampleRounds && !shown.Contains(Kind(k[0], side)))
			.OrderByDescending(k => k.Count)
			.ThenBy(k => Kind(k[0], side), StringComparer.Ordinal)
			.Select(k => new RoundPattern(k, Models(WithSpots(Newest(k), side)), 0, 0d, null))
			.Where(p => p.Models.Count > 0);

		return found.Concat(examples).ToList();
	}

	/// <summary>The kinds of rounds played at least twice, the most common first; nothing has to win. Meant for pistol,
	/// eco and force rounds, which are too few for the similarity threshold of <see cref="Find"/>.</summary>
	public static List<RoundPattern> Frequent(IReadOnlyList<RoundOutline> outlines, MapSide side) =>
		outlines
			.GroupBy(o => Kind(o, side))
			.Where(k => k.Count() >= BestPlaysRules.FrequentTacticRounds)
			.OrderByDescending(k => k.Count())
			.ThenByDescending(k => k.Count(o => o.Round.Won))
			.ThenBy(k => k.Key, StringComparer.Ordinal)
			.Select(k => k.ToList())
			.Select(k => new RoundPattern(
				k, Models(WithSpots(Newest(k), side), withLost: true), k.Select(o => o.Round.SeriesKey).Distinct().Count(), 0d, null)
			{
				ByFrequency = true
			})
			.ToList();

	/// <summary>The grenades of all rounds grouped by type and landing, each with the index of its round.</summary>
	public static List<List<(int Index, PlayThrow Throw)>> ThrowClusters(IReadOnlyList<RoundOutline> rounds) =>
		rounds
			.SelectMany((round, index) => round.Round.Throws.Select(t => (Index: index, Throw: t)))
			.GroupBy(x => x.Throw.Type)
			.OrderBy(g => g.Key)
			.SelectMany(type => SpotClusterer.Cluster(
				type.ToList(), x => x.Throw.Land, BestPlaysRules.SpotRadius, BestPlaysRules.SpotHeight))
			.ToList();

	/// <summary>Distances of all pairs of rounds with the kind of each round; only read by the diagnostics, to choose the
	/// threshold.</summary>
	public static (double[,] Distances, IReadOnlyList<string> Kinds) Compare(IReadOnlyList<RoundOutline> rounds, MapSide side) =>
		(Distances(WithSpots(rounds.ToList(), side)), rounds.Select(r => Kind(r, side)).ToList());

	#endregion

	#region Private Methods

	// What a round is called by: how the site was reached (T side) or whether it had to be won back (CT side).
	private static string Kind(RoundOutline outline, MapSide side)
	{
		var phases = outline.Phases;
		if (side == MapSide.CT)
		{
			return $"{phases.Site}:{phases.Has(PlayPhase.Retake)}";
		}

		var control = phases.Has(PlayPhase.MidControl) ? "mid" : phases.ControlZone ?? string.Empty;
		return $"{phases.Site}:{phases.Has(PlayPhase.Rotation)}:{control}";
	}

	private static List<RoundOutline> Newest(IReadOnlyList<RoundOutline> group) =>
		group
			.OrderByDescending(o => o.Play.PlayedAtUtc)
			.ThenBy(o => o.Round.MatchKey, StringComparer.Ordinal)
			.ThenBy(o => o.Round.Number)
			.Take(BestPlaysRules.MaxGroupRounds)
			.OrderBy(o => o.Round.MatchKey, StringComparer.Ordinal)
			.ThenBy(o => o.Round.Number)
			.ToList();

	private static List<RoundOutline> WithSpots(List<RoundOutline> group, MapSide side)
	{
		var spots = group.Select(_ => new HashSet<int>()).ToList();
		var id = 0;
		foreach (var cluster in ThrowClusters(group))
		{
			foreach (var (index, thrown) in cluster)
			{
				// What the T side throws after the plant answers the retake, not the plan.
				if (side == MapSide.CT || group[index].Play.Plant is not { } plant || thrown.Second < plant.Second)
				{
					spots[index].Add(id);
				}
			}

			id++;
		}

		return group.Select((o, i) => o with { ThrowSpots = spots[i] }).ToList();
	}

	// The densest neighbourhood, again and again, until none is big enough.
	private static IEnumerable<RoundPattern> Patterns(List<RoundOutline> group, IRoundChance chance, MapSide side)
	{
		var rounds = WithSpots(Newest(group), side);
		var distances = Distances(rounds);
		var free = Enumerable.Range(0, rounds.Count).ToList();

		while (free.Count >= BestPlaysRules.ProTacticRounds)
		{
			var best = free
				.Select(i =>
				{
					var near = free.Where(j => distances[i, j] <= BestPlaysRules.SimilarRounds).ToList();
					return (Near: near, Average: near.Average(j => distances[i, j]));
				})
				.OrderByDescending(x => x.Near.Count)
				.ThenBy(x => x.Average)
				.First();
			if (best.Near.Count < BestPlaysRules.ProTacticRounds)
			{
				yield break;
			}

			free = free.Except(best.Near).ToList();
			if (Evaluate(best.Near.Select(i => rounds[i]).ToList(), chance, side) is { } pattern)
			{
				yield return pattern;
			}
		}
	}

	private static RoundPattern? Evaluate(List<RoundOutline> rounds, IRoundChance chance, MapSide side)
	{
		var series = rounds.Select(r => r.Round.SeriesKey).Distinct().Count();
		if (series < BestPlaysRules.ProSeries)
		{
			return null;
		}

		var values = rounds
			.Select(r => (r.Round.SeriesKey, Won: r.Round.Won ? 1d : 0d, Expected: chance.For(side, r.Play.Start, r.Round.SeriesKey)))
			.ToList();
		var difference = Uncertainty.Estimate(values.Select(v => (v.SeriesKey, v.Won - v.Expected)).ToList());
		return difference.Value > 0d
			? new RoundPattern(rounds, Models(rounds), series, values.Average(v => v.Expected), difference)
			: null;
	}

	// The won rounds, the most typical first; one that lost players early, met rivals on an eco or lacks lineups has less
	// to show. With lost rounds allowed they come after every won one.
	private static List<RoundOutline> Models(List<RoundOutline> rounds, bool withLost = false)
	{
		var distances = Distances(rounds);
		return rounds
			.Select((round, i) => (Round: round, Cost: Cost(round, rounds.Count > 1
				? Enumerable.Range(0, rounds.Count).Where(j => j != i).Average(j => distances[i, j])
				: 0d)))
			.Where(x => withLost || x.Round.Round.Won)
			.OrderByDescending(x => x.Round.Round.Won)
			.ThenBy(x => x.Cost)
			.ThenBy(x => x.Round.Round.MatchKey, StringComparer.Ordinal)
			.ThenBy(x => x.Round.Round.Number)
			.Select(x => x.Round)
			.ToList();
	}

	private static double Cost(RoundOutline outline, double distance)
	{
		var alive = outline.Positions[1].Count(p => p is not null);
		var throws = outline.Round.Throws;
		return distance
			+ (alive < BestPlaysRules.ModelPlayers ? BestPlaysRules.FewPlayersPenalty : 0d)
			+ (outline.Play.EnemyBuy is BuyType.Eco or BuyType.SemiEco ? BestPlaysRules.WeakRivalPenalty : 0d)
			+ (throws.Count(t => t.Lineup is not null) * 2 < throws.Count ? BestPlaysRules.MissingLineupsPenalty : 0d);
	}

	private static double[,] Distances(IReadOnlyList<RoundOutline> rounds)
	{
		var distances = new double[rounds.Count, rounds.Count];
		for (var i = 0; i < rounds.Count; i++)
		{
			for (var j = i + 1; j < rounds.Count; j++)
			{
				distances[i, j] = distances[j, i] = RoundSimilarity.Distance(rounds[i], rounds[j]);
			}
		}

		return distances;
	}

	#endregion
}
