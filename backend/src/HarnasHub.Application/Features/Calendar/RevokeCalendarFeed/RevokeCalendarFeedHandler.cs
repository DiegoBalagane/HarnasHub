#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Calendar.GetCalendarFeedToken;
using HarnasHub.Application.Features.Calendar.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Calendar.RevokeCalendarFeed;

/// <summary>Handles <see cref="RevokeCalendarFeedCommand"/>: a new feed version makes every earlier link invalid.</summary>
public class RevokeCalendarFeedHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, ICalendarFeedTokens tokens)
	: IRequestHandler<RevokeCalendarFeedCommand, ErrorOr<CalendarFeedTokenDto>>
{
	#region Public Methods

	public async Task<ErrorOr<CalendarFeedTokenDto>> Handle(RevokeCalendarFeedCommand request, CancellationToken cancellationToken)
	{
		var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == currentUser.UserId, cancellationToken);
		if (user is null)
		{
			return CalendarErrors.FeedNotFound;
		}

		user.CalendarFeedVersion++;
		await dbContext.SaveChangesAsync(cancellationToken);

		return new CalendarFeedTokenDto(user.Id, tokens.Create(user.Id, user.SessionVersion, user.CalendarFeedVersion));
	}

	#endregion
}
