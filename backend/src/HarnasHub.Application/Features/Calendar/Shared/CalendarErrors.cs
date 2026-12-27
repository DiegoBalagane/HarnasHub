using ErrorOr;

namespace HarnasHub.Application.Features.Calendar.Shared;

/// <summary>Domain errors for the Calendar feature slice.</summary>
public static class CalendarErrors
{
	public static Error EventNotFound => Error.NotFound(
		"Calendar.EventNotFound",
		"Nie znaleziono wydarzenia.");

	/// <summary>A subscription link that is wrong, outdated or belongs to no team member.</summary>
	public static Error FeedNotFound => Error.NotFound(
		"Calendar.FeedNotFound",
		"Link do kalendarza jest nieaktualny.");
}
