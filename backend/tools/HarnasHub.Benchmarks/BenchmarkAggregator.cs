#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Benchmarks;

/// <summary>Turns the metrics of many demos into reference values per map, side and role. One player is one observation:
/// their counters are added up over all demos of the map first, and only players who reach the metric's minimum sample
/// there are counted.</summary>
public static class BenchmarkAggregator
{
	#region Public Methods

	/// <summary>A row for every group seen in the data; groups with too few players carry no values.</summary>
	public static IReadOnlyList<BenchmarkRow> Aggregate(IEnumerable<MatchPlayerMetrics> matches, RoleMap roles, int minimumPlayers)
	{
		var groups = new Dictionary<(MapName Map, MapSide Side, TeamRole? Role, PlayerMetricId Id, string? Variant), List<PlayerMetric>>();

		foreach (var onMap in matches.Where(m => m.MapName is not null).GroupBy(m => m.MapName!.Value))
		{
			foreach (var player in PlayerMetricCombiner.Combine(onMap))
			{
				foreach (var metric in player.Metrics)
				{
					Add((onMap.Key, metric.Side, null, metric.Id, metric.Variant), metric);
					if (roles.Resolve(player.SteamId64, onMap.Key, metric.Side) is { } role)
					{
						Add((onMap.Key, metric.Side, role, metric.Id, metric.Variant), metric);
					}
				}
			}
		}

		return groups
			.OrderBy(g => g.Key.Map).ThenBy(g => g.Key.Side).ThenBy(g => g.Key.Role)
			.ThenBy(g => g.Key.Id).ThenBy(g => g.Key.Variant, StringComparer.Ordinal)
			.Select(g => Row(g.Key.Map, g.Key.Side, g.Key.Role, g.Key.Id, g.Key.Variant, g.Value, minimumPlayers))
			.ToList();

		void Add((MapName, MapSide, TeamRole?, PlayerMetricId, string?) key, PlayerMetric metric)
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

	private static BenchmarkRow Row(
		MapName map, MapSide side, TeamRole? role, PlayerMetricId id, string? variant, List<PlayerMetric> players, int minimumPlayers)
	{
		var qualified = players.Where(p => p.Value is not null).ToList();
		var row = new BenchmarkRow(map, side, role, id, variant)
		{
			Players = qualified.Count,
			PlayersSeen = players.Count,
			Samples = qualified.Sum(p => p.SampleSize),
			MinimumSample = PlayerMetricRules.MinimumSample(id)
		};

		if (qualified.Count < minimumPlayers)
		{
			return row;
		}

		var values = qualified.Select(p => p.Value!.Value).Order().ToList();
		return row with
		{
			Status = BenchmarkRow.Ok,
			Median = Quantile(values, 0.5),
			Percentile25 = Quantile(values, 0.25),
			Percentile75 = Quantile(values, 0.75)
		};
	}

	#endregion
}
