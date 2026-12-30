using ErrorOr;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Tactics.CreateTactic;

/// <summary>Creates a tactic for a map and side: empty, or with the given players and steps. Coach/Manager only.</summary>
public record CreateTacticCommand(
	MapName MapName,
	MapSide Side,
	string Name,
	EconomyType Economy,
	string? Note,
	List<TacticPlayerDto>? Players = null,
	List<TacticStepDto>? Steps = null,
	bool AddThrowsToNadeLibrary = false) : IRequest<ErrorOr<TacticDetailDto>>;
