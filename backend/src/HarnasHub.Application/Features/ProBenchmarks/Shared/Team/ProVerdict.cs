namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>How our value stands next to the pro one.</summary>
public enum ProVerdict
{
	Better = 0,
	Worse = 1,
	NoClearDifference = 2,
	Different = 3,
	TooFewRounds = 4,
	NoReference = 5
}

/// <summary>Where a comparison is read: one match is a hint, the statistics of a map are a verdict.</summary>
public enum ComparisonScope
{
	Match = 0,
	Map = 1
}

/// <summary>The only place with limits of "better" and "worse".</summary>
public static class ProVerdictRules
{
	#region Private Fields

	private const double MatchZ = 1.645;
	private const double MatchDifference = 0.10;
	private const double MapZ = 1.96;
	private const double MapDifference = 0.05;

	// Rounding must not decide a difference that is exactly at the limit.
	private const double Tolerance = 1e-9;

	#endregion

	#region Public Methods

	/// <summary>Our <paramref name="x"/> of <paramref name="n"/> against the pro <paramref name="proX"/> of
	/// <paramref name="proN"/>. Better or worse only when the gap is unlikely by chance and large enough to matter.</summary>
	public static ProVerdict Judge(int x, int n, int proX, int proN, TeamMeasureDirection direction, ComparisonScope scope)
	{
		if (n <= 0 || proN <= 0 || direction == TeamMeasureDirection.Neutral)
		{
			return ProVerdict.NoClearDifference;
		}

		var p1 = (x + 1d) / (n + 2d);
		var p2 = (proX + 1d) / (proN + 2d);
		var z = (p1 - p2) / Math.Sqrt(p1 * (1d - p1) / (n + 2d) + p2 * (1d - p2) / (proN + 2d));
		var difference = (double)x / n - (double)proX / proN;
		var (zLimit, differenceLimit) = scope == ComparisonScope.Match ? (MatchZ, MatchDifference) : (MapZ, MapDifference);

		if (Math.Abs(z) < zLimit || Math.Abs(difference) < differenceLimit - Tolerance)
		{
			return ProVerdict.NoClearDifference;
		}

		return difference > 0 == (direction == TeamMeasureDirection.MoreIsBetter) ? ProVerdict.Better : ProVerdict.Worse;
	}

	#endregion
}
