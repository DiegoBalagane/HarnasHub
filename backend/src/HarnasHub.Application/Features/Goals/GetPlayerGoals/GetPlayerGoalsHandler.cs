#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Goals.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Goals.GetPlayerGoals;

/// <summary>Handles <see cref="GetPlayerGoalsQuery"/>.</summary>
public class GetPlayerGoalsHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetPlayerGoalsQuery, ErrorOr<List<PlayerGoalDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<PlayerGoalDto>>> Handle(GetPlayerGoalsQuery request, CancellationToken cancellationToken)
	{
		var userId = request.UserId ?? currentUser.UserId;
		if (!GoalAccess.CanReach(currentUser, userId))
		{
			return GoalErrors.NotYours;
		}

		var goals = await dbContext.PlayerGoals.AsNoTracking()
			.Where(g => g.UserId == userId)
			.OrderBy(g => g.CreatedAtUtc)
			.ToListAsync(cancellationToken);
		if (goals.Count == 0)
		{
			return new List<PlayerGoalDto>();
		}

		var longest = goals.Max(g => g.Matches);
		// Newest first; a match without KAST is dropped per metric, so a few spare rows are read.
		var stats = await dbContext.PlayerMatchStats.AsNoTracking()
			.Where(s => s.UserId == userId)
			.Join(dbContext.MatchResults, s => s.MatchResultId, r => r.Id, (s, r) => new { Stat = s, r.PlayedAtUtc })
			.OrderByDescending(x => x.PlayedAtUtc)
			.Take(longest * 3)
			.Select(x => x.Stat)
			.ToListAsync(cancellationToken);

		return goals.Select(goal => Progress(goal, stats)).ToList();
	}

	#endregion

	#region Private Methods

	private static PlayerGoalDto Progress(PlayerGoal goal, List<PlayerMatchStat> newestFirst)
	{
		var values = newestFirst
			.Select(stat => Value(stat, goal.Metric))
			.OfType<double>()
			.Take(goal.Matches)
			.Reverse()
			.ToList();

		return new PlayerGoalDto(
			goal.Id, goal.UserId, goal.Metric.ToString(), goal.Target, goal.Matches,
			values.Count(value => value >= goal.Target), values);
	}

	private static double? Value(PlayerMatchStat stat, GoalMetric metric) => metric switch
	{
		GoalMetric.Rating => stat.Rating,
		GoalMetric.Kast => stat.KastPercentage,
		GoalMetric.Adr => stat.Adr,
		GoalMetric.Headshot => stat.HeadshotPercentage,
		_ => null
	};

	#endregion
}
