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

	/// <summary>The throws made from the same lineup: those within a few degrees of the typical view angles. Empty when no
	/// lineup was recorded.</summary>
	public static List<PlayThrow> SameLineup(IReadOnlyList<PlayThrow> throws)
	{
		var aimed = throws.Where(t => t.Lineup is not null).ToList();
		if (aimed.Count == 0)
		{
			return [];
		}

		// The middle one of a circle: the yaw with the least turning to all the others.
		var yaw = aimed
			.Select(t => t.Lineup!.Yaw)
			.OrderBy(candidate => aimed.Sum(t => (double)Turn(candidate, t.Lineup!.Yaw)))
			.ThenBy(candidate => candidate)
			.First();
		var pitch = Median(aimed.Select(t => t.Lineup!.Pitch));
		return aimed
			.Where(t => Turn(yaw, t.Lineup!.Yaw) <= BestPlaysRules.LineupDegrees
				&& MathF.Abs(pitch - t.Lineup!.Pitch) <= BestPlaysRules.LineupDegrees)
			.ToList();
	}

	/// <summary>The lineup of a throw as shown to the user, or null when none was recorded.</summary>
	public static LineupDto? Lineup(PlayThrow thrown)
	{
		if (thrown.Lineup is not { } lineup)
		{
			return null;
		}

		var movement = !lineup.OnGround ? ThrowMovement.Jumping
			: lineup.Speed < BestPlaysRules.StandingSpeed ? ThrowMovement.Standing
			: lineup.Speed <= BestPlaysRules.WalkingSpeed ? ThrowMovement.Walking
			: ThrowMovement.Running;
		return new LineupDto(lineup.X, lineup.Y, lineup.Z, lineup.Pitch, lineup.Yaw, movement, lineup.Crouched,
			thrown.Approach?.RadarX, thrown.Approach?.RadarY);
	}

	#endregion

	#region Private Methods

	private static float Turn(float from, float to) => MathF.Abs(MathF.IEEERemainder(from - to, 360f));

	private static (double X, double Y) Centre(IEnumerable<Spot> spots)
	{
		var list = spots.ToList();
		return (list.Average(s => (double)s.X), list.Average(s => (double)s.Y));
	}

	private static double Distance(Spot spot, (double X, double Y) centre) =>
		Math.Sqrt(Math.Pow(spot.X - centre.X, 2) + Math.Pow(spot.Y - centre.Y, 2));

	#endregion
}
