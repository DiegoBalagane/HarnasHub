#region Usings

using ErrorOr;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProCoverage;

/// <summary>Lists how well every map is covered with pro demos.</summary>
public record GetProCoverageQuery : IRequest<ErrorOr<ProCoverageDto>>;

/// <summary>One map: its pro demos, the series among them, and how many of each are still missing.</summary>
public record ProMapCoverageDto(
	MapName Map, int Demos, int Series, ProCoverageStatus Status, int DemosNeeded, int SeriesNeeded);

/// <summary><paramref name="Goal"/> demos per map are worth aiming for; <paramref name="PendingDemos"/> stored earlier are
/// still being computed. Maps with gaps come first.</summary>
public record ProCoverageDto(int Goal, int PendingDemos, IReadOnlyList<ProMapCoverageDto> Maps);
