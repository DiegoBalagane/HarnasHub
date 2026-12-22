namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Adds up the metrics of several matches, so the minimum samples can be reached. Matches without a metric's
/// data contribute nothing to it.</summary>
public static class PlayerMetricCombiner
{
	#region Public Methods

	/// <summary>Sums counters and samples per player, metric, side and variant.</summary>
	public static IReadOnlyList<PlayerMetrics> Combine(IEnumerable<MatchPlayerMetrics> matches) => matches
		.SelectMany(m => m.Players)
		.GroupBy(p => p.SteamId64)
		.OrderBy(g => g.Key)
		.Select(g => new PlayerMetrics(g.Key, g.Last().Name, g
			.SelectMany(p => p.Metrics)
			.GroupBy(m => (m.Side, m.Id, m.Variant))
			.OrderBy(x => x.Key.Side).ThenBy(x => x.Key.Id).ThenBy(x => x.Key.Variant, StringComparer.Ordinal)
			.Select(x => Sum(x.ToList()))
			.ToList()))
		.ToList();

	#endregion

	#region Private Methods

	private static PlayerMetric Sum(List<PlayerMetric> rows)
	{
		var zones = rows
			.SelectMany(r => r.ZoneCounts ?? new Dictionary<string, int>())
			.GroupBy(z => z.Key)
			.ToDictionary(z => z.Key, z => z.Sum(v => v.Value));

		return rows[0] with
		{
			// The most frequent zone of the total is not the sum of each match's most frequent one.
			Numerator = zones.Count > 0 ? zones.Values.Max() : rows.Sum(r => r.Numerator),
			SampleSize = rows.Sum(r => r.SampleSize),
			Collected = rows.Any(r => r.Collected),
			ZoneCounts = zones.Count > 0 ? zones : null
		};
	}

	#endregion
}
