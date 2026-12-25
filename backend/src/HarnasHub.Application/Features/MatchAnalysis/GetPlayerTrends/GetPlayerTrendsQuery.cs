#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetPlayerTrends;

/// <summary>Reads how the metrics of this match's players changed over their recent matches.</summary>
public record GetPlayerTrendsQuery(Guid MatchResultId) : IRequest<ErrorOr<PlayerTrendsDto>>;

/// <summary>Trends of our players who played in the match, ordered by name.</summary>
public record PlayerTrendsDto(IReadOnlyList<PlayerTrendDto> Players);

/// <summary>One player's trend; <paramref name="Metrics"/> holds only those with enough samples in both windows.</summary>
public record PlayerTrendDto(string SteamId64, string PlayerName, int RecentMatches, int PreviousMatches, IReadOnlyList<MetricTrendDto> Metrics);

/// <summary>One metric in both windows; <paramref name="Id"/> has the form <c>Name:Side[:Variant]</c>.</summary>
public record MetricTrendDto(
	string Id,
	int RecentNumerator,
	int RecentSample,
	int PreviousNumerator,
	int PreviousSample,
	TrendDirection Direction);
