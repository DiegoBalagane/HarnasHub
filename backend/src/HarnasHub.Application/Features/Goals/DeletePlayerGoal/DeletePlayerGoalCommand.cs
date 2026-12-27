using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Goals.DeletePlayerGoal;

/// <summary>Removes one goal (its player or the staff).</summary>
public record DeletePlayerGoalCommand(Guid GoalId) : IRequest<ErrorOr<Success>>;
