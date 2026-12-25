#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

/// <summary>Errors of the key moments and their approval.</summary>
public static class KeyMomentsErrors
{
	/// <summary>What the coach was looking at is no longer what the server computes.</summary>
	public static Error Changed => Error.Conflict(
		"KeyMoments.Changed", "Dane meczu lub model się zmieniły. Odśwież stronę i sprawdź momenty jeszcze raz.");

	/// <summary>An id that is not one of the computed moments.</summary>
	public static Error UnknownMoment => Error.Validation("KeyMoments.UnknownMoment", "Wybrano moment, którego nie ma w tym meczu.");

	/// <summary>The approval file could not be written or removed.</summary>
	public static Error ApprovalNotSaved => Error.Failure("KeyMoments.ApprovalNotSaved", "Nie udało się zapisać zmiany. Spróbuj ponownie.");
}
