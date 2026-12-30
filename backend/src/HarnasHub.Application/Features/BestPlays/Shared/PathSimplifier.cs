namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Reduces a walked path to the few points that keep its shape (Douglas–Peucker on radar fractions).</summary>
public static class PathSimplifier
{
	#region Private Fields

	private const float ToleranceStep = 1.5f;

	#endregion

	#region Public Methods

	/// <summary>The kept points between the first and the last one, both of which are left out. The tolerance grows until
	/// at most <paramref name="maxPoints"/> remain.</summary>
	public static List<Spot> Between(IReadOnlyList<Spot> points, int maxPoints)
	{
		if (points.Count <= 2)
		{
			return [];
		}

		for (var tolerance = BestPlaysRules.PathTolerance; ; tolerance *= ToleranceStep)
		{
			var kept = new bool[points.Count];
			Keep(points, 0, points.Count - 1, tolerance, kept);
			if (kept.Count(k => k) <= maxPoints)
			{
				return points.Where((_, i) => kept[i]).ToList();
			}
		}
	}

	#endregion

	#region Private Methods

	private static void Keep(IReadOnlyList<Spot> points, int from, int to, float tolerance, bool[] kept)
	{
		var (farthest, distance) = (-1, tolerance);
		for (var i = from + 1; i < to; i++)
		{
			var current = FromSegment(points[i], points[from], points[to]);
			if (current > distance)
			{
				(farthest, distance) = (i, current);
			}
		}

		if (farthest < 0)
		{
			return;
		}

		kept[farthest] = true;
		Keep(points, from, farthest, tolerance, kept);
		Keep(points, farthest, to, tolerance, kept);
	}

	private static float FromSegment(Spot point, Spot start, Spot end)
	{
		var (dx, dy) = (end.RadarX - start.RadarX, end.RadarY - start.RadarY);
		var length = dx * dx + dy * dy;
		var along = length <= 0f
			? 0f
			: Math.Clamp(((point.RadarX - start.RadarX) * dx + (point.RadarY - start.RadarY) * dy) / length, 0f, 1f);
		return MathF.Sqrt(
			MathF.Pow(point.RadarX - start.RadarX - along * dx, 2) + MathF.Pow(point.RadarY - start.RadarY - along * dy, 2));
	}

	#endregion
}
