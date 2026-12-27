#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Core.Entities;

/// <summary>A precomputed reference value from pro demos; recalculated whenever those demos change.</summary>
public class ProBenchmark
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>The map, or null for all maps.</summary>
	public MapName? MapName { get; set; }

	/// <summary>Side the numbers were collected on.</summary>
	public MapSide Side { get; set; }

	/// <summary>Metric number from section 3 of <c>docs/ARCHITECTURE-AI-COACH.md</c>.</summary>
	public int MetricId { get; set; }

	/// <summary>Clutch size or map name; empty for metrics without a variant.</summary>
	public string Variant { get; set; } = string.Empty;

	/// <summary>Median over the counted players; null when there are too few of them.</summary>
	public double? Median { get; set; }

	/// <summary>Lower quartile.</summary>
	public double? Percentile25 { get; set; }

	/// <summary>Upper quartile.</summary>
	public double? Percentile75 { get; set; }

	/// <summary>Whether the value comes from the small sample level.</summary>
	public bool SmallSample { get; set; }

	/// <summary>Players who reached the minimum sample of the row's level.</summary>
	public int Players { get; set; }

	/// <summary>Players with collected data, including those below the minimum.</summary>
	public int PlayersSeen { get; set; }

	/// <summary>Events behind the values, summed over the counted players.</summary>
	public int Samples { get; set; }

	#endregion
}
