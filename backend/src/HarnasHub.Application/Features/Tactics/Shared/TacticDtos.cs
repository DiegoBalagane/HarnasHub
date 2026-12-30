using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>One saved tactic without its steps — used for the browsable list.</summary>
public record TacticDto(
	Guid Id,
	MapName MapName,
	MapSide Side,
	string Name,
	string Economy,
	string? Note,
	Guid CreatedByUserId,
	int StepCount,
	int ThrowCount);

/// <summary>A tactic with its players and steps; <paramref name="MySlots"/> are the slots of the signed-in member.</summary>
public record TacticDetailDto(
	Guid Id,
	MapName MapName,
	MapSide Side,
	string Name,
	string Economy,
	string? Note,
	Guid CreatedByUserId,
	List<TacticPlayerDto> Players,
	List<TacticStepDto> Steps,
	List<int> MySlots);
