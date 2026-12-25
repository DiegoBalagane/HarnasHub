using HarnasHub.Application.Common.Querying;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Stats.GetMyStatsHistory;

/// <summary>Handles <see cref="GetMyStatsHistoryQuery"/>.</summary>
public class GetMyStatsHistoryHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetMyStatsHistoryQuery, ErrorOr<List<PlayerStatHistoryEntryDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<PlayerStatHistoryEntryDto>>> Handle(
		GetMyStatsHistoryQuery request,
		CancellationToken cancellationToken)
	{
		var userId = currentUser.UserId;

		var newestFirst = await (
			from stat in dbContext.PlayerMatchStats
			join match in dbContext.MatchResults on stat.MatchResultId equals match.Id
			where stat.UserId == userId
			orderby match.PlayedAtUtc descending
			select new PlayerStatHistoryEntryDto(
				match.Id, match.PlayedAtUtc, match.Opponent, stat.Kills, stat.Deaths, stat.Assists, stat.Adr, stat.HeadshotPercentage, stat.Rating))
			.Page(request.Limit, request.Offset, ListLimits.StatsHistory)
			.ToListAsync(cancellationToken);

		// The cap keeps the newest matches; the chart still reads oldest first.
		newestFirst.Reverse();
		return newestFirst;
	}

	#endregion
}
