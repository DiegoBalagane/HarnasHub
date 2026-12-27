using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Calendar.GetCalendarFeed;

/// <summary>The iCalendar feed behind a subscription link; anonymous, the token is the only credential.</summary>
public record GetCalendarFeedQuery(Guid UserId, string Token) : IRequest<ErrorOr<string>>;
