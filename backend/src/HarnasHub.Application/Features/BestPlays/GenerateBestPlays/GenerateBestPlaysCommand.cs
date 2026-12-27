#region Usings

using ErrorOr;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.BestPlays.GenerateBestPlays;

/// <summary>Finds the best grenades and tactics of one map and side in pro demos or our matches. Runs as a background
/// job; Coach/Manager only, enforced at the endpoint.</summary>
public record GenerateBestPlaysCommand(MapName MapName, MapSide Side, PlaySource Source, int NadeCount, int TacticCount)
	: IRequest<ErrorOr<BestPlaysDto>>;
