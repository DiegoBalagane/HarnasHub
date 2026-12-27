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
}
