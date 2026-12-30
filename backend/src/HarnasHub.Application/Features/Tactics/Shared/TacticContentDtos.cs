#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

// The content of a tactic, in the same shape whether it is read or saved. The order of the arrays is the order of the
// items; a save replaces them all, so steps, throws and points carry no ids.

/// <summary>One of the five places of a tactic.</summary>
public record TacticPlayerDto(int Slot, string? Label, string? Task, Guid? AssignedUserId = null, TeamRole? AssignedRole = null);

/// <summary>One step of the round.</summary>
public record TacticStepDto(
	TacticPhase Phase,
	int? Second,
	string Title,
	string? Description,
	float? BombX,
	float? BombY,
	List<TacticStepPositionDto> Positions,
	List<TacticThrowDto> Throws,
	List<TacticPointDto> Points)
{
	// A request may leave the arrays out.
	public List<TacticStepPositionDto> Positions { get; init; } = Positions ?? [];
	public List<TacticThrowDto> Throws { get; init; } = Throws ?? [];
	public List<TacticPointDto> Points { get; init; } = Points ?? [];
}

/// <summary>A player's spot at the start of a step and the way from it, as x, y pairs.</summary>
public record TacticStepPositionDto(int Slot, float X, float Y, List<float> Path, bool IsRotation = false, string? Note = null)
{
	public List<float> Path { get; init; } = Path ?? [];
}

/// <summary>A grenade thrown during a step.</summary>
public record TacticThrowDto(
	int? Slot,
	GrenadeType Type,
	float? ThrowX,
	float? ThrowY,
	float LandX,
	float LandY,
	float? Second = null,
	string? Purpose = null,
	Guid? NadeEntryId = null,
	TacticThrowLineupDto? Lineup = null);

/// <summary>The thrower's stance at the release of a grenade.</summary>
public record TacticThrowLineupDto(
	float X,
	float Y,
	float Z,
	float Pitch,
	float Yaw,
	ThrowStyle Movement,
	bool Crouched,
	float? ApproachX = null,
	float? ApproachY = null);

/// <summary>A radar note of a step.</summary>
public record TacticPointDto(
	float X,
	float Y,
	string? Description,
	Guid? NadeEntryId = null,
	Guid? AssignedUserId = null,
	TeamRole? AssignedRole = null);
