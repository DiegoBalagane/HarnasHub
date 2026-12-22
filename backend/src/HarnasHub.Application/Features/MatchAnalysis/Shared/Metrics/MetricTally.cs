#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// Mutable counters behind the metric calculators, keyed by player, side, metric and variant.
internal sealed class MetricTally
{
	#region Private Types

	private sealed class Cell
	{
		public int Numerator;
		public int Sample;
		public bool Collected;
		public Dictionary<string, int>? Zones;
	}

	#endregion

	#region Private Fields

	private readonly Dictionary<(long Player, MapSide Side, PlayerMetricId Id, string? Variant), Cell> _cells = [];

	#endregion

	#region Public Methods

	// Declares a row so a metric with no samples is still reported (as "no data") instead of missing.
	public void Register(long player, MapSide side, PlayerMetricId id, string? variant, bool collected) =>
		_cells.TryAdd((player, side, id, variant), new Cell { Collected = collected });

	// Adds to a registered row; rows whose source data is missing stay at zero.
	public void Add(long player, MapSide side, PlayerMetricId id, int numerator, int sample = 1, string? variant = null)
	{
		if (_cells.TryGetValue((player, side, id, variant), out var cell) && cell.Collected)
		{
			cell.Numerator += numerator;
			cell.Sample += sample;
		}
	}

	// One death in a zone (null = outside every zone); the counter is the most frequent zone's deaths.
	public void AddDeathZone(long player, MapSide side, string? variant, string? zone)
	{
		if (!_cells.TryGetValue((player, side, PlayerMetricId.RepeatedDeathZone, variant), out var cell) || !cell.Collected)
		{
			return;
		}

		cell.Sample++;
		if (zone is null)
		{
			return;
		}

		cell.Zones ??= [];
		cell.Zones[zone] = cell.Zones.GetValueOrDefault(zone) + 1;
		cell.Numerator = cell.Zones.Values.Max();
	}

	public IReadOnlyList<PlayerMetric> For(long player) => _cells
		.Where(c => c.Key.Player == player)
		.OrderBy(c => c.Key.Side).ThenBy(c => c.Key.Id).ThenBy(c => c.Key.Variant, StringComparer.Ordinal)
		.Select(c => new PlayerMetric(c.Key.Id, c.Key.Side, c.Key.Variant, c.Value.Numerator, c.Value.Sample, c.Value.Collected)
		{
			ZoneCounts = c.Value.Zones
		})
		.ToList();

	#endregion
}
