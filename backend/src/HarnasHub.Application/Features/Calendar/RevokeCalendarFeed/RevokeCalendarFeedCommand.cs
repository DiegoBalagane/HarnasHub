using ErrorOr;
using HarnasHub.Application.Features.Calendar.GetCalendarFeedToken;
using MediatR;

namespace HarnasHub.Application.Features.Calendar.RevokeCalendarFeed;

/// <summary>Kills the signed-in member's subscription link and returns the data of a new one.</summary>
public record RevokeCalendarFeedCommand : IRequest<ErrorOr<CalendarFeedTokenDto>>;
