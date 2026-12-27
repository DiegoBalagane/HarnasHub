using ErrorOr;

namespace HarnasHub.Application.Features.Agenda.Shared;

/// <summary>Domain errors for the training agenda.</summary>
public static class AgendaErrors
{
	/// <summary>The event the agenda belongs to doesn't exist.</summary>
	public static Error EventNotFound => Error.NotFound("Agenda.EventNotFound", "Nie znaleziono wydarzenia.");

	/// <summary>The agenda point doesn't exist, e.g. it was removed meanwhile.</summary>
	public static Error ItemNotFound => Error.NotFound("Agenda.ItemNotFound", "Nie znaleziono punktu agendy.");
}
