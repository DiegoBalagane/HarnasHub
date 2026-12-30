#region Usings

using ErrorOr;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.BestPlays.GenerateBestPlays;

/// <summary>Finds the best grenades and whole-round tactics of one map and side in pro demos. Runs as a background job;
/// Coach/Manager only, enforced at the endpoint.</summary>
public record GenerateBestPlaysCommand(
	MapName MapName, MapSide Side, int NadeCount, int TacticCount, RoundKind RoundKind = RoundKind.Any)
	: IRequest<ErrorOr<BestPlaysDto>>;
