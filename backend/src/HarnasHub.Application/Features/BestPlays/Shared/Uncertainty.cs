namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>A mean with its 95% interval; the bounds are null when there are too few series.</summary>
public record EstimateDto(double Value, double? Low, double? High);

/// <summary>How much a result can be trusted.</summary>
public enum EvidenceLevel
{
	Confirmed = 0,
	Preliminary = 1,

	/// <summary>One real round shown because nothing similar repeats often enough; it proves nothing.</summary>
	Example = 2,

	/// <summary>A pistol, eco or force play seen often enough to call it common; it says nothing about winning.</summary>
	Frequent = 3
}

/// <summary>Interval, pull towards zero and label shared by grenades and tactics.</summary>
public static class Uncertainty
{
	#region Private Fields

	private const int Resamples = 2000;
	private const int Seed = 20261227;

	#endregion

	#region Public Methods

	/// <summary>The mean of the values with an interval from resampling whole series with a fixed seed.</summary>
	public static EstimateDto Estimate(IReadOnlyList<(string Series, double Value)> values)
	{
		var mean = values.Average(v => v.Value);
		var series = values
			.GroupBy(v => v.Series)
			.OrderBy(g => g.Key, StringComparer.Ordinal)
			.Select(g => (Sum: g.Sum(v => v.Value), Count: g.Count()))
			.ToArray();
		if (series.Length < BestPlaysRules.IntervalMinSeries)
		{
			return new EstimateDto(mean, null, null);
		}

		var random = new Random(Seed);
		var means = new double[Resamples];
		for (var i = 0; i < Resamples; i++)
		{
			var sum = 0d;
			var count = 0;
			for (var j = 0; j < series.Length; j++)
			{
				var picked = series[random.Next(series.Length)];
				sum += picked.Sum;
				count += picked.Count;
			}

			means[i] = sum / count;
		}

		Array.Sort(means);
		return new EstimateDto(mean, means[(int)(Resamples * 0.025)], means[(int)(Resamples * 0.975) - 1]);
	}

	/// <summary>The ranking score: n × mean / (n + k).</summary>
	public static double Shrink(int rounds, double mean, int k) => rounds * mean / (rounds + k);

	/// <summary>Label of a result chosen by how often it is played: few rounds of the result or of the whole kind are
	/// said so.</summary>
	public static EvidenceLevel FrequencyLabel(int rounds, int kindRounds) =>
		rounds >= BestPlaysRules.FrequentResultRounds && kindRounds >= BestPlaysRules.FrequentSampleRounds
			? EvidenceLevel.Frequent
			: EvidenceLevel.Preliminary;

	/// <summary>Confirmed only with enough rounds and series and an interval wholly above zero.</summary>
	public static EvidenceLevel Label(int rounds, int series, EstimateDto estimate) =>
		rounds >= BestPlaysRules.ConfirmedRounds && series >= BestPlaysRules.ConfirmedSeries && estimate.Low > 0d
			? EvidenceLevel.Confirmed
			: EvidenceLevel.Preliminary;

	#endregion
}
