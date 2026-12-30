using ErrorOr;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Tactics.UpdateTactic;

/// <summary>Replaces a tactic's metadata, players and all of its steps in one save. Coach/Manager only.</summary>
public record UpdateTacticCommand(
	Guid TacticId,
	string Name,
	EconomyType Economy,
	string? Note,
	List<TacticPlayerDto> Players,
	List<TacticStepDto> Steps) : IRequest<ErrorOr<TacticDetailDto>>;
