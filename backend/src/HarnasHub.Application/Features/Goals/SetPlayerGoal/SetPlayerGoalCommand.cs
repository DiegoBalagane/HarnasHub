using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Goals.SetPlayerGoal;

/// <summary>Sets (or replaces) the goal of one metric; a null <paramref name="UserId"/> means the signed-in member.</summary>
public record SetPlayerGoalCommand(Guid? UserId, GoalMetric Metric, double Target, int Matches) : IRequest<ErrorOr<Success>>;
