using ErrorOr;

namespace HarnasHub.Application.Features.Goals.Shared;

/// <summary>Domain errors for development goals.</summary>
public static class GoalErrors
{
	/// <summary>The goal doesn't exist.</summary>
	public static Error NotFound => Error.NotFound("Goals.NotFound", "Nie znaleziono celu.");

	/// <summary>Only the staff set or see goals of other players.</summary>
	public static Error NotYours => Error.Forbidden("Goals.NotYours", "Cele innych graczy ustawia trener lub manager.");

	/// <summary>The player the goal is for doesn't exist in the squad.</summary>
	public static Error UnknownPlayer => Error.Validation("Goals.UnknownPlayer", "Nie ma takiego zawodnika w składzie.");
}
