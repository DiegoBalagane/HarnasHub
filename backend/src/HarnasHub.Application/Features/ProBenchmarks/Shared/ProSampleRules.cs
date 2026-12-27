#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>The second, smaller sample level of the pro reference values, used when too few players reach a metric's full
/// minimum (<c>PlayerMetricRules</c>). Both numbers are starting estimates.</summary>
public static class ProSampleRules
{
	#region Public Fields

	/// <summary>Fewest events a player needs to count towards a small-sample value.</summary>
	public const int MinimumPlayerSample = 5;

	/// <summary>Fewest events all counted players need together.</summary>
	public const int MinimumTotalSample = 40;

	#endregion

	#region Public Methods

	/// <summary>Not for <see cref="PlayerMetricId.RepeatedDeathZone"/>: its counter is the largest of the zones, so with a
	/// few deaths the share is always too high.</summary>
	public static bool AllowsSmallSample(PlayerMetricId id) => id != PlayerMetricId.RepeatedDeathZone;

	/// <summary>Sample each player needs in a row without a full-sample value.</summary>
	public static int FallbackMinimumSample(PlayerMetricId id) =>
		AllowsSmallSample(id) ? MinimumPlayerSample : PlayerMetricRules.MinimumSample(id);

	#endregion
}
