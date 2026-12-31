using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Tactics.GetMyTacticTasks;

/// <summary>What saved tactics ask of the signed-in member, through their player slot or a point assigned to them or to
/// one of their roles.</summary>
public record GetMyTacticTasksQuery(MapName? MapName) : IRequest<ErrorOr<List<MyTacticTaskDto>>>;

/// <summary>What kind of task a row is.</summary>
public enum MyTacticTaskKind
{
	/// <summary>The member plays one of the five slots.</summary>
	Player = 0,
	Throw = 1,
	/// <summary>A spot with a note or a rotation; just standing somewhere is not a task.</summary>
	Position = 2,
	Point = 3
}

/// <summary>One task with the tactic it belongs to; the step fields are empty for <see cref="MyTacticTaskKind.Player"/>.</summary>
public record MyTacticTaskDto(
	Guid TacticId,
	string TacticName,
	string MapName,
	string Side,
	string? PlayerLabel,
	int? StepNumber,
	string? StepTitle,
	int? Second,
	MyTacticTaskKind Kind,
	string? Description,
	string? NadeTitle,
	string Economy,
	Guid? NadeEntryId);
