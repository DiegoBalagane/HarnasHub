#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Goals.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Goals.DeletePlayerGoal;

/// <summary>Handles <see cref="DeletePlayerGoalCommand"/>.</summary>
public class DeletePlayerGoalHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<DeletePlayerGoalCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(DeletePlayerGoalCommand request, CancellationToken cancellationToken)
	{
		var goal = await dbContext.PlayerGoals.FirstOrDefaultAsync(g => g.Id == request.GoalId, cancellationToken);
		if (goal is null)
		{
			return GoalErrors.NotFound;
		}

		if (!GoalAccess.CanReach(currentUser, goal.UserId))
		{
			return GoalErrors.NotYours;
		}

		dbContext.PlayerGoals.Remove(goal);
		await dbContext.SaveChangesAsync(cancellationToken);

		return Result.Success;
	}

	#endregion
}
