using ErrorOr;
using HarnasHub.Application.Features.Goals.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Goals.GetPlayerGoals;

/// <summary>Goals of one player with their progress; a null <paramref name="UserId"/> means the signed-in member.</summary>
public record GetPlayerGoalsQuery(Guid? UserId) : IRequest<ErrorOr<List<PlayerGoalDto>>>;
