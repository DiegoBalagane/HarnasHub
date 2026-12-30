namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>What two rounds are compared by: where the five players were at three moments (dead ones are null), the spots
/// their grenades landed in and the start of the entry.</summary>
public record RoundOutline(
	SideRound Round, RoundPhases Phases, IReadOnlyList<IReadOnlyList<Spot?>> Positions, IReadOnlySet<int> ThrowSpots)
{
	#region Public Properties

	/// <summary>The round's own data; an outline is only made of rounds that have it.</summary>
	public RoundPlay Play => Round.Play!;

	#endregion

	#region Public Methods

	/// <summary>The outline of a round; the grenade spots are only known within a group, so they are filled in later.</summary>
	public static RoundOutline Create(SideRound round, RoundPhases phases)
	{
		var play = round.Play!;
		int[] seconds =
		[
			PhaseDetector.SetupSecond(play, phases, null), phases.EntryStart, phases.EntryStart + BestPlaysRules.AfterEntrySeconds
		];
		return new RoundOutline(
			round,
			phases,
			seconds.Select(second => (IReadOnlyList<Spot?>)play.Team.Select(p => p.At(second)).ToList()).ToList(),
			new HashSet<int>());
	}

	#endregion
}

/// <summary>How different two rounds are, from 0 to 1.</summary>
public static class RoundSimilarity
{
	#region Private Fields

	private static readonly int[][] Orders = Permutations([0, 1, 2, 3, 4]).ToArray();

	#endregion

	#region Public Methods

	/// <summary>The weighted distance of the positions, the grenades and the time of the entry.</summary>
	public static double Distance(RoundOutline a, RoundOutline b) =>
		BestPlaysRules.PositionWeight * a.Positions.Zip(b.Positions, Positions).Average()
		+ BestPlaysRules.ThrowWeight * Throws(a.ThrowSpots, b.ThrowSpots)
		+ BestPlaysRules.TimeWeight * Math.Min(1d, Math.Abs(a.Phases.EntryStart - b.Phases.EntryStart) / BestPlaysRules.FullTimeDifference);

	#endregion

	#region Private Methods

	// Rounds are won by places, not by names: the best pairing of the two fives counts.
	private static double Positions(IReadOnlyList<Spot?> a, IReadOnlyList<Spot?> b)
	{
		Span<double> costs = stackalloc double[25];
		for (var i = 0; i < 5; i++)
		{
			for (var j = 0; j < 5; j++)
			{
				costs[i * 5 + j] = (a[i], b[j]) switch
				{
					(null, null) => 0d,
					({ } x, { } y) => Math.Min(1d, x.DistanceTo(y) / BestPlaysRules.FullPositionDistance),
					_ => 1d
				};
			}
		}

		var best = double.MaxValue;
		foreach (var order in Orders)
		{
			var cost = 0d;
			for (var i = 0; i < 5; i++)
			{
				cost += costs[i * 5 + order[i]];
			}

			best = Math.Min(best, cost);
		}

		return best / 5d;
	}

	private static double Throws(IReadOnlySet<int> a, IReadOnlySet<int> b)
	{
		if (a.Count == 0 && b.Count == 0)
		{
			return 0.5;
		}

		var common = a.Count(b.Contains);
		return 1d - (double)common / (a.Count + b.Count - common);
	}

	private static IEnumerable<int[]> Permutations(int[] items)
	{
		if (items.Length <= 1)
		{
			yield return items;
			yield break;
		}

		for (var i = 0; i < items.Length; i++)
		{
			var rest = items.Where((_, index) => index != i).ToArray();
			foreach (var tail in Permutations(rest))
			{
				yield return [items[i], .. tail];
			}
		}
	}

	#endregion
}
