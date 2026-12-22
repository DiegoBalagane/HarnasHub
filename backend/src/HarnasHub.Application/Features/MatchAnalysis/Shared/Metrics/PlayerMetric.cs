#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>The per-player metrics, numbered as in section 3 of <c>docs/ARCHITECTURE-AI-COACH.md</c>.</summary>
public enum PlayerMetricId
{
	OpeningSuccess = 1,
	OpeningInvolvement = 2,
	TradedDeaths = 3,
	TradeOpportunitiesUsed = 4,
	IsolatedDeaths = 5,
	Kast = 6,
	EarlyDeaths = 7,
	DeathsAfterAdvantage = 8,
	Clutches = 9,
	PostPlant = 10,
	Retake = 11,
	RepeatedDeathZone = 12,
	EnemiesPerFlash = 13,
	FlashToKill = 14,
	TeamBlindsPerFlash = 15,
	LibraryGrenades = 16,
	FullBuyDifferential = 17,
	AwpDifferential = 18,
	Adr = 19,
	UnusedGrenadeValue = 20
}

/// <summary>Whether a metric has a value, too few samples, or no source data at all.</summary>
public enum PlayerMetricStatus
{
	Ok = 0,
	InsufficientSample = 1,
	NotCollected = 2
}

/// <summary>One metric of one player on one side. The counter and the sample are kept (not the ratio) so matches can be
/// added up; <paramref name="Variant"/> is the clutch size (metric 9) or the map name (metrics 12 and 16), else null.
/// <paramref name="Collected"/> false means the timeline lacks the data the metric needs.</summary>
public record PlayerMetric(PlayerMetricId Id, MapSide Side, string? Variant, int Numerator, int SampleSize, bool Collected)
{
	/// <summary>Deaths per zone, only for <see cref="PlayerMetricId.RepeatedDeathZone"/>.</summary>
	public IReadOnlyDictionary<string, int>? ZoneCounts { get; init; }

	/// <summary>Smallest sample this metric is shown for.</summary>
	public int MinimumSample => PlayerMetricRules.MinimumSample(Id);

	/// <summary>Whether <see cref="Value"/> can be shown.</summary>
	public PlayerMetricStatus Status =>
		!Collected ? PlayerMetricStatus.NotCollected
		: SampleSize < MinimumSample ? PlayerMetricStatus.InsufficientSample
		: PlayerMetricStatus.Ok;

	/// <summary>Counter divided by sample (a ratio, a per-round number or dollars); null unless <see cref="Status"/> is Ok.</summary>
	public double? Value => Status == PlayerMetricStatus.Ok ? (double)Numerator / SampleSize : null;
}

/// <summary>All metrics of one of our players.</summary>
public record PlayerMetrics(long SteamId64, string Name, IReadOnlyList<PlayerMetric> Metrics);

/// <summary>Metrics of our players in one match; empty when our team couldn't be determined.</summary>
public record MatchPlayerMetrics(MapName? MapName, IReadOnlyList<PlayerMetrics> Players);
