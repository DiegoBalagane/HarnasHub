#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProBenchmarks;

/// <summary>The stored reference values. Manager only.</summary>
public record GetProBenchmarksQuery : IRequest<ErrorOr<ProBenchmarksDto>>;

/// <summary><paramref name="DemoCount"/> demos carry metrics. <paramref name="MinimumPlayerSample"/> and
/// <paramref name="MinimumTotalSample"/> are the limits of the small sample level.</summary>
public record ProBenchmarksDto(
	int MinimumPlayers,
	int MinimumPlayerSample,
	int MinimumTotalSample,
	int DemoCount,
	IReadOnlyList<ProBenchmarkDto> Values);

/// <summary>One reference value; no median means too few players. <paramref name="Map"/> null is all maps.
/// <paramref name="MinimumSample"/> is the sample each counted player needed.</summary>
public record ProBenchmarkDto(
	MapName? Map,
	MapSide Side,
	PlayerMetricId Metric,
	string? Variant,
	double? Median,
	double? Percentile25,
	double? Percentile75,
	bool SmallSample,
	int Players,
	int PlayersSeen,
	int Samples,
	int MinimumSample);
