#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Calendar.GetCalendarFeed;

/// <summary>Handles <see cref="GetCalendarFeedQuery"/>: every refusal looks the same, so the link reveals nothing.</summary>
public class GetCalendarFeedHandler(IApplicationDbContext dbContext, ICalendarFeedTokens tokens)
	: IRequestHandler<GetCalendarFeedQuery, ErrorOr<string>>
{
	#region Private Fields

	/// <summary>How far back past events stay in the feed, so a calendar app does not erase recent history.</summary>
	private static readonly TimeSpan History = TimeSpan.FromDays(30);

	private const int MaxEvents = 500;

	#endregion

	#region Public Methods

	public async Task<ErrorOr<string>> Handle(GetCalendarFeedQuery request, CancellationToken cancellationToken)
	{
		var account = await dbContext.Users.AsNoTracking()
			.Where(user => user.Id == request.UserId && user.AccessLevel != AccessLevel.Guest)
			.Select(user => new { user.SessionVersion, user.CalendarFeedVersion })
			.FirstOrDefaultAsync(cancellationToken);

		if (account is null || !tokens.IsValid(request.UserId, account.SessionVersion, account.CalendarFeedVersion, request.Token))
		{
			return CalendarErrors.FeedNotFound;
		}

		var since = DateTime.UtcNow - History;
		var events = await dbContext.Events.AsNoTracking()
			.Where(e => e.StartsAtUtc >= since)
			.OrderBy(e => e.StartsAtUtc)
			.Take(MaxEvents)
			.ToListAsync(cancellationToken);

		return CalendarFeedBuilder.Build(events);
	}

	#endregion
}
