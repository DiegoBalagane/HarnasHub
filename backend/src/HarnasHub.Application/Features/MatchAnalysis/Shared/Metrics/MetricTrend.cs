namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Whether a metric changed for the player: <see cref="Unclear"/> when the difference can be chance.</summary>
public enum TrendDirection
{
	Better = 0,
	Worse = 1,
	Unclear = 2
}

/// <summary>Compares two windows of a metric. Only shares (counter at most the sample) have a trend; per-round sums would
/// need per-match variance.</summary>
public static class MetricTrend
{
	#region Private Fields

	private const double Z95 = 1.96;

	#endregion

	#region Public Methods

	/// <summary>Whether the metric is a share with a clear better direction. Opening involvement is left out: more is not
	/// better or worse, it depends on the role.</summary>
	public static bool IsComparable(PlayerMetricId id) => id is not (
		PlayerMetricId.OpeningInvolvement or PlayerMetricId.EnemiesPerFlash or PlayerMetricId.TeamBlindsPerFlash
		or PlayerMetricId.FullBuyDifferential or PlayerMetricId.AwpDifferential or PlayerMetricId.Adr
		or PlayerMetricId.UnusedGrenadeValue);

	/// <summary>Direction of the change, using a 95% interval of the difference of two shares (Agresti–Caffo).</summary>
	public static TrendDirection Compare(PlayerMetricId id, int recent, int recentSample, int previous, int previousSample)
	{
		var (now, nowVariance) = Adjusted(recent, recentSample);
		var (before, beforeVariance) = Adjusted(previous, previousSample);
		var difference = now - before;
		if (Math.Abs(difference) <= Z95 * Math.Sqrt(nowVariance + beforeVariance))
		{
			return TrendDirection.Unclear;
		}

		return difference > 0 != LowerIsBetter(id) ? TrendDirection.Better : TrendDirection.Worse;
	}

	#endregion

	#region Private Methods

	private static bool LowerIsBetter(PlayerMetricId id) =>
		id is PlayerMetricId.IsolatedDeaths or PlayerMetricId.EarlyDeaths or PlayerMetricId.DeathsAfterAdvantage
			or PlayerMetricId.RepeatedDeathZone;

	private static (double Share, double Variance) Adjusted(int counter, int sample)
	{
		var share = (counter + 1d) / (sample + 2);
		return (share, share * (1 - share) / (sample + 2));
	}

	#endregion
}
