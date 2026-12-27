using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Goals.DeletePlayerGoal;
using HarnasHub.Application.Features.Goals.GetPlayerGoals;
using HarnasHub.Application.Features.Goals.SetPlayerGoal;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Api.Endpoints.Goals;

/// <summary>Player development goals under /api/goals.</summary>
public class GoalsEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/goals").WithTags("Goals").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/", async (Guid? userId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetPlayerGoalsQuery(userId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/", async (SetPlayerGoalRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new SetPlayerGoalCommand(request.UserId, request.Metric, request.Target, request.Matches);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapDelete("/{goalId:guid}", async (Guid goalId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeletePlayerGoalCommand(goalId), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}

/// <summary>Request body for PUT /api/goals.</summary>
public record SetPlayerGoalRequest(Guid? UserId, GoalMetric Metric, double Target, int Matches);
