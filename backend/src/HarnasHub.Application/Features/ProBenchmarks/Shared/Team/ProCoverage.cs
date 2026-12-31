namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>How well a map is covered with pro demos.</summary>
public enum ProCoverageStatus
{
	None = 0,
	Few = 1,
	Enough = 2,
	Good = 3
}

/// <summary>What a map's number of pro demos and series means.</summary>
public static class ProCoverage
{
	#region Public Methods

	/// <summary>Fewer than 5 demos give nothing, fewer than 10 a thin value; the goal is the recommended number.</summary>
	public static ProCoverageStatus Status(int demos, int goal) =>
		demos < TeamBenchmarkAggregator.SmallDemos ? ProCoverageStatus.None
		: demos < TeamBenchmarkAggregator.FullDemos ? ProCoverageStatus.Few
		: demos < goal ? ProCoverageStatus.Enough
		: ProCoverageStatus.Good;

	/// <summary>Demos still missing until the map is compared with its own values.</summary>
	public static int DemosNeeded(int demos) => Math.Max(0, TeamBenchmarkAggregator.FullDemos - demos);

	/// <summary>Series still missing until a value can be given at all.</summary>
	public static int SeriesNeeded(int series) => Math.Max(0, TeamBenchmarkAggregator.MinimumSeries - series);

	#endregion
}
