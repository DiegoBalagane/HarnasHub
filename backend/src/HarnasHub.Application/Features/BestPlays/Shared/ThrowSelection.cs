#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Picks the throw that stands for a group and describes how to repeat it.</summary>
public static class ThrowSelection
{
	#region Public Methods

	/// <summary>The real throw closest to the middle of the group, one with a lineup whenever there is one. Never an
	/// average, because an averaged lineup cannot be thrown.</summary>
	public static PlayThrow Representative(IReadOnlyList<PlayThrow> throws)
	{
		var land = Centre(throws.Select(t => t.Land));
		var from = Centre(throws.Select(t => t.From));
		return throws
			.OrderBy(t => t.Lineup is null)
			.ThenBy(t => Distance(t.Land, land) + Distance(t.From, from))
			.First();
	}

	/// <summary>Middle value.</summary>
	public static float Median(IEnumerable<float> values)
	{
		var sorted = values.Order().ToList();
		var middle = sorted.Count / 2;
		return MathF.Round(sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2f, 1);
	}

	/// <summary>The lineup of a throw as shown to the user, or null when none was recorded.</summary>
	public static LineupDto? Lineup(DemoThrowLineup? lineup)
	{
		if (lineup is null)
		{
			return null;
		}

		var movement = !lineup.OnGround ? ThrowMovement.Jumping
			: lineup.Speed < BestPlaysRules.StandingSpeed ? ThrowMovement.Standing
			: lineup.Speed <= BestPlaysRules.WalkingSpeed ? ThrowMovement.Walking
			: ThrowMovement.Running;
		return new LineupDto(lineup.X, lineup.Y, lineup.Z, lineup.Pitch, lineup.Yaw, movement, lineup.Crouched);
	}

	#endregion

	#region Private Methods

	private static (double X, double Y) Centre(IEnumerable<Spot> spots)
	{
		var list = spots.ToList();
		return (list.Average(s => (double)s.X), list.Average(s => (double)s.Y));
	}

	private static double Distance(Spot spot, (double X, double Y) centre) =>
		Math.Sqrt(Math.Pow(spot.X - centre.X, 2) + Math.Pow(spot.Y - centre.Y, 2));

	#endregion
}
