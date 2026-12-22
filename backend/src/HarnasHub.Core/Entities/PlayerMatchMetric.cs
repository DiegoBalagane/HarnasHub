#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Core.Entities;

/// <summary>One per-player metric of one match: the counter and the sample rather than the ratio, so matches can be added up.</summary>
public class PlayerMatchMetric
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>The match (loose link, like the rest of the app).</summary>
	public Guid MatchResultId { get; set; }

	/// <summary>The player as the demo knows them; the account is found by the same SteamID64.</summary>
	public long SteamId64 { get; set; }

	/// <summary>Side the numbers were collected on.</summary>
	public MapSide Side { get; set; }

	/// <summary>Metric number from section 3 of <c>docs/ARCHITECTURE-AI-COACH.md</c>.</summary>
	public int MetricId { get; set; }

	/// <summary>Clutch size or map name; empty for metrics without a variant.</summary>
	public string Variant { get; set; } = string.Empty;

	/// <summary>Counter of the metric.</summary>
	public int Numerator { get; set; }

	/// <summary>Sample size of the metric.</summary>
	public int SampleSize { get; set; }

	/// <summary>False when the match's timeline lacked the data the metric needs.</summary>
	public bool Collected { get; set; }

	/// <summary>Deaths per zone as JSON, only for the repeated death zone metric.</summary>
	public string? ZoneCountsJson { get; set; }

	#endregion
}
