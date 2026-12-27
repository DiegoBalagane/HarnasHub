using ErrorOr;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Calendar.CreateEvent;

/// <summary>Creates a new calendar event, or a weekly series when <c>RepeatOn</c> names weekdays (the first one is returned).
/// Coach/Manager only — enforced at the endpoint.</summary>
public record CreateEventCommand(
	string Title,
	EventType Type,
	DateTime StartsAtUtc,
	DateTime? EndsAtUtc,
	string? Location,
	string? Url,
	string? Notes,
	string? Opponent = null,
	List<DayOfWeek>? RepeatOn = null,
	int RepeatWeeks = 1) : IRequest<ErrorOr<EventDto>>;
