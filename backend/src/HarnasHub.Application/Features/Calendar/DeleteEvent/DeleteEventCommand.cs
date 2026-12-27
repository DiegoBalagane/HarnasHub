using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Calendar.DeleteEvent;

/// <summary>Deletes a calendar event, or with <paramref name="IncludeFollowing"/> also the later ones of its series.
/// Coach/Manager only — enforced at the endpoint.</summary>
public record DeleteEventCommand(Guid EventId, bool IncludeFollowing = false) : IRequest<ErrorOr<Success>>;
