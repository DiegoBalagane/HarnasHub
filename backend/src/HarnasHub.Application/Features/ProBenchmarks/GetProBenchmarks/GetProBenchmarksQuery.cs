#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProBenchmarks;

/// <summary>The stored reference values. Manager only.</summary>
public record GetProBenchmarksQuery : IRequest<ErrorOr<ProBenchmarksDto>>;

/// <summary><paramref name="DemoCount"/> demos carry metrics; <paramref name="RolePlayers"/> players have a role.</summary>
public record ProBenchmarksDto(int MinimumPlayers, int DemoCount, int RolePlayers, IReadOnlyList<ProBenchmarkDto> Values);

/// <summary>One reference value; no median means too few players. <paramref name="Map"/> null is all maps,
/// <paramref name="Role"/> null all players.</summary>
public record ProBenchmarkDto(
	MapName? Map,
	MapSide Side,
	TeamRole? Role,
	PlayerMetricId Metric,
	string? Variant,
	double? Median,
	double? Percentile25,
	double? Percentile75,
	int Players,
	int PlayersSeen,
	int Samples,
	int MinimumSample);
