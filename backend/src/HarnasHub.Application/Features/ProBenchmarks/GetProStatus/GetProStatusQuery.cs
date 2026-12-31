#region Usings

using ErrorOr;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProStatus;

/// <summary>Which pro demos <paramref name="Map"/> is compared with; without a map, only all maps count.</summary>
public record GetProStatusQuery(MapName? Map) : IRequest<ErrorOr<ProStatusDto>>;
