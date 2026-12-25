#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>Reference value of one metric for one group; <paramref name="Map"/> null means all maps,
/// <paramref name="Role"/> null means all players.</summary>
public record BenchmarkRow(MapName? Map, MapSide Side, TeamRole? Role, PlayerMetricId Metric, string? Variant)
{
	#region Public Fields

	/// <summary>Fewest players with a big enough sample a group needs before it gets a value (a starting estimate).</summary>
	public const int DefaultMinimumPlayers = 5;

	/// <summary>Status of a row with values.</summary>
	public const string Ok = "ok";

	/// <summary>Status of a row whose sample is too small.</summary>
	public const string NoData = "brak danych";

	#endregion

	#region Public Properties

	/// <summary><see cref="Ok"/> or <see cref="NoData"/>.</summary>
	public string Status { get; init; } = NoData;

	/// <summary>Median over the qualified players.</summary>
	public double? Median { get; init; }

	/// <summary>Lower quartile (spread).</summary>
	public double? Percentile25 { get; init; }

	/// <summary>Upper quartile (spread).</summary>
	public double? Percentile75 { get; init; }

	/// <summary>Players who reached the minimum sample.</summary>
	public int Players { get; init; }

	/// <summary>Players in the group, including those below the minimum.</summary>
	public int PlayersSeen { get; init; }

	/// <summary>Events behind the values, summed over the qualified players.</summary>
	public int Samples { get; init; }

	/// <summary>Sample each player needs.</summary>
	public int MinimumSample { get; init; }

	#endregion
}
