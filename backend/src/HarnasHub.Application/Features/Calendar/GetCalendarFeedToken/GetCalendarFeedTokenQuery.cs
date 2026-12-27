using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Calendar.GetCalendarFeedToken;

/// <summary>Returns what the signed-in member needs to subscribe to the team calendar.</summary>
public record GetCalendarFeedTokenQuery : IRequest<ErrorOr<CalendarFeedTokenDto>>;

/// <summary>The member id and secret token of their calendar subscription link.</summary>
public record CalendarFeedTokenDto(Guid UserId, string Token);
