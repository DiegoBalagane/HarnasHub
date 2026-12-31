#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Core.Entities;

/// <summary>A precomputed value of one team measure from pro demos; recalculated whenever those demos change.</summary>
public class ProTeamBenchmark
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>The map, or null for all maps.</summary>
	public MapName? MapName { get; set; }

	/// <summary>Side the numbers were collected on.</summary>
	public MapSide Side { get; set; }

	/// <summary>Code of the measure, e.g. "full-buy".</summary>
	public string Measure { get; set; } = string.Empty;

	/// <summary>Clutch size, result of the previous round or a CT setup; empty for measures without a variant.</summary>
	public string Variant { get; set; } = string.Empty;

	/// <summary>Demos with data.</summary>
	public int Demos { get; set; }

	/// <summary>Distinct series among those demos.</summary>
	public int Series { get; set; }

	/// <summary>Team, side and demo combinations with data.</summary>
	public int Observations { get; set; }

	/// <summary>Successes summed over the observations; 0 for seconds and counts.</summary>
	public int Numerator { get; set; }

	/// <summary>Cases behind the value.</summary>
	public int Samples { get; set; }

	/// <summary>The pro value: a share of the cases, or the median of seconds or counts.</summary>
	public double Value { get; set; }

	/// <summary>Lower quartile over the observations; null when there are too few of them.</summary>
	public double? Low { get; set; }

	/// <summary>Upper quartile.</summary>
	public double? High { get; set; }

	/// <summary>Whether the value comes from the small sample level.</summary>
	public bool SmallSample { get; set; }

	#endregion
}
