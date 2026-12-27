#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Calendar.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Calendar.GetCalendarFeedToken;

/// <summary>Handles <see cref="GetCalendarFeedTokenQuery"/>.</summary>
public class GetCalendarFeedTokenHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, ICalendarFeedTokens tokens)
	: IRequestHandler<GetCalendarFeedTokenQuery, ErrorOr<CalendarFeedTokenDto>>
{
	#region Public Methods

	public async Task<ErrorOr<CalendarFeedTokenDto>> Handle(GetCalendarFeedTokenQuery request, CancellationToken cancellationToken)
	{
		var account = await dbContext.Users
			.Where(user => user.Id == currentUser.UserId)
			.Select(user => new { user.SessionVersion, user.CalendarFeedVersion })
			.FirstOrDefaultAsync(cancellationToken);

		if (account is null)
		{
			return CalendarErrors.FeedNotFound;
		}

		return new CalendarFeedTokenDto(currentUser.UserId, tokens.Create(currentUser.UserId, account.SessionVersion, account.CalendarFeedVersion));
	}

	#endregion
}
