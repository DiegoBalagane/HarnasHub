#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using HarnasHub.Application.Features.Goals.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Goals.SetPlayerGoal;

/// <summary>Handles <see cref="SetPlayerGoalCommand"/>.</summary>
public class SetPlayerGoalHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<SetPlayerGoalCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(SetPlayerGoalCommand request, CancellationToken cancellationToken)
	{
		var userId = request.UserId ?? currentUser.UserId;
		if (!GoalAccess.CanReach(currentUser, userId))
		{
			return GoalErrors.NotYours;
		}

		if (!await dbContext.Users.WherePlaysInSquad().AnyAsync(u => u.Id == userId, cancellationToken))
		{
			return GoalErrors.UnknownPlayer;
		}

		var goal = await dbContext.PlayerGoals
			.FirstOrDefaultAsync(g => g.UserId == userId && g.Metric == request.Metric, cancellationToken);
		if (goal is null)
		{
			goal = new PlayerGoal { Id = Guid.NewGuid(), UserId = userId, Metric = request.Metric, CreatedAtUtc = DateTime.UtcNow };
			dbContext.PlayerGoals.Add(goal);
		}

		goal.Target = request.Target;
		goal.Matches = request.Matches;
		goal.SetByUserId = currentUser.UserId;
		await dbContext.SaveChangesAsync(cancellationToken);

		return Result.Success;
	}

	#endregion
}
