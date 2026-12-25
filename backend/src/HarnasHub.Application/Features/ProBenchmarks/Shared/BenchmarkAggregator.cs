#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>Turns the metrics of many demos into reference values per map (and over all maps), side and role. One player is
/// one observation: their counters are added up over all demos of the group first, and only players who reach the metric's
/// minimum sample there are counted.</summary>
public static class BenchmarkAggregator
{
	#region Public Methods

	/// <summary>A row for every group seen in the data; groups with too few players carry no values.</summary>
	public static IReadOnlyList<BenchmarkRow> Aggregate(IEnumerable<MatchPlayerMetrics> matches, RoleMap roles, int minimumPlayers)
	{
		var groups = new Dictionary<(MapName? Map, MapSide Side, TeamRole? Role, PlayerMetricId Id, string? Variant), List<PlayerMetric>>();
		var onPool = matches.Where(m => m.MapName is not null).ToList();

		foreach (var onMap in onPool.GroupBy(m => m.MapName!.Value))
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

		AddAllMaps(onPool, null);
		foreach (var role in Enum.GetValues<TeamRole>())
		{
			// A player's role can differ by map, so only the maps played in this role count towards it.
			AddAllMaps(onPool.Select(m => InRole(m, roles, role)), role);
		}

		return groups
			.OrderBy(g => g.Key.Map).ThenBy(g => g.Key.Side).ThenBy(g => g.Key.Role)
			.ThenBy(g => g.Key.Id).ThenBy(g => g.Key.Variant, StringComparer.Ordinal)
			.Select(g => Row(new BenchmarkRow(g.Key.Map, g.Key.Side, g.Key.Role, g.Key.Id, g.Key.Variant), g.Value, minimumPlayers))
			.ToList();

		void AddAllMaps(IEnumerable<MatchPlayerMetrics> source, TeamRole? role)
		{
			foreach (var metric in PlayerMetricCombiner.Combine(source).SelectMany(p => p.Metrics).Where(m => !IsPerMap(m.Id)))
			{
				Add((null, metric.Side, role, metric.Id, metric.Variant), metric);
			}
		}

		void Add((MapName?, MapSide, TeamRole?, PlayerMetricId, string?) key, PlayerMetric metric)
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

	private static MatchPlayerMetrics InRole(MatchPlayerMetrics match, RoleMap roles, TeamRole role) => match with
	{
		Players = match.Players
			.Select(p => p with { Metrics = p.Metrics.Where(m => roles.Resolve(p.SteamId64, match.MapName!.Value, m.Side) == role).ToList() })
			.Where(p => p.Metrics.Count > 0)
			.ToList()
	};

	private static BenchmarkRow Row(BenchmarkRow row, List<PlayerMetric> players, int minimumPlayers)
	{
		var qualified = players.Where(p => p.Value is not null).ToList();
		row = row with
		{
			Players = qualified.Count,
			PlayersSeen = players.Count,
			Samples = qualified.Sum(p => p.SampleSize),
			MinimumSample = PlayerMetricRules.MinimumSample(row.Metric)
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
