#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>Turns the metrics of many demos into reference values per map (and over all maps) and side. One player is
/// one observation: their counters are added up over all demos of the group first. A group takes the players who reach the
/// metric's minimum sample there; when there are too few of them, it falls back to the small sample of
/// <see cref="ProSampleRules"/>, where the metric allows one.</summary>
public static class BenchmarkAggregator
{
	#region Public Methods

	/// <summary>A row for every group seen in the data; groups with too few players carry no values.</summary>
	public static IReadOnlyList<BenchmarkRow> Aggregate(IEnumerable<MatchPlayerMetrics> matches, int minimumPlayers)
	{
		var groups = new Dictionary<(MapName? Map, MapSide Side, PlayerMetricId Id, string? Variant), List<PlayerMetric>>();
		var onPool = matches.Where(m => m.MapName is not null).ToList();

		foreach (var onMap in onPool.GroupBy(m => m.MapName!.Value))
		{
			foreach (var metric in PlayerMetricCombiner.Combine(onMap).SelectMany(p => p.Metrics))
			{
				Add((onMap.Key, metric.Side, metric.Id, metric.Variant), metric);
			}
		}

		foreach (var metric in PlayerMetricCombiner.Combine(onPool).SelectMany(p => p.Metrics).Where(m => !IsPerMap(m.Id)))
		{
			Add((null, metric.Side, metric.Id, metric.Variant), metric);
		}

		return groups
			.OrderBy(g => g.Key.Map).ThenBy(g => g.Key.Side)
			.ThenBy(g => g.Key.Id).ThenBy(g => g.Key.Variant, StringComparer.Ordinal)
			.Select(g => Row(new BenchmarkRow(g.Key.Map, g.Key.Side, g.Key.Id, g.Key.Variant), g.Value, minimumPlayers))
			.ToList();

		void Add((MapName?, MapSide, PlayerMetricId, string?) key, PlayerMetric metric)
		{
			if (!groups.TryGetValue(key, out var list))
			{
				groups[key] = list = [];
			}

			list.Add(metric);
		}
	}

	/// <summary>Quantile of sorted values with linear interpolation between neighbours.</summary>
	public static double Quantile(IReadOnlyList<double> sorted, double fraction)
	{
		var position = (sorted.Count - 1) * fraction;
		var low = (int)Math.Floor(position);
		var high = (int)Math.Ceiling(position);
		return sorted[low] + (sorted[high] - sorted[low]) * (position - low);
	}

	#endregion

	#region Private Methods

	// Their variant is the map itself, so they have no value over all maps.
	private static bool IsPerMap(PlayerMetricId id) => id is PlayerMetricId.RepeatedDeathZone or PlayerMetricId.LibraryGrenades;

	private static BenchmarkRow Row(BenchmarkRow row, List<PlayerMetric> players, int minimumPlayers)
	{
		var collected = players.Where(p => p.Collected).ToList();
		var full = collected.Where(p => p.Status == PlayerMetricStatus.Ok).ToList();
		var isFull = full.Count >= minimumPlayers;
		var allowsSmall = ProSampleRules.AllowsSmallSample(row.Metric);
		var minimumSample = isFull
			? PlayerMetricRules.MinimumSample(row.Metric)
			: ProSampleRules.FallbackMinimumSample(row.Metric);
		var counted = isFull ? full : collected.Where(p => p.SampleSize >= minimumSample).ToList();
		var samples = counted.Sum(p => p.SampleSize);
		row = row with
		{
			Players = counted.Count,
			PlayersSeen = collected.Count,
			Samples = samples,
			MinimumSample = minimumSample
		};

		if (!isFull && (!allowsSmall || counted.Count < minimumPlayers || samples < ProSampleRules.MinimumTotalSample))
		{
			return row;
		}

		// Not PlayerMetric.Value: it is null below the metric's own minimum, which a small sample is.
		var values = counted.Select(p => (double)p.Numerator / p.SampleSize).Order().ToList();
		return row with
		{
			Status = BenchmarkRow.Ok,
			SmallSample = !isFull,
			Median = Quantile(values, 0.5),
			Percentile25 = Quantile(values, 0.25),
			Percentile75 = Quantile(values, 0.75)
		};
	}

	#endregion
}
