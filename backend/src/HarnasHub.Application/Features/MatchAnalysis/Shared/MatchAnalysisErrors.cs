#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Domain errors for the MatchAnalysis feature slice.</summary>
public static class MatchAnalysisErrors
{
	/// <summary>The rules produce no insight with this code for this match.</summary>
	public static Error InsightNotFound => Error.NotFound(
		"MatchAnalysis.InsightNotFound",
		"Tego wniosku nie ma już w analizie meczu — odśwież stronę.");

	/// <summary>The feedback entry doesn't exist or belongs to someone else.</summary>
	public static Error RatingNotFound => Error.NotFound(
		"MatchAnalysis.RatingNotFound",
		"Nie znaleziono Twojej oceny.");

	/// <summary>The list of shared findings couldn't be read or written.</summary>
	public static Error SharingUnavailable => Error.Failure(
		"MatchAnalysis.SharingUnavailable",
		"Nie udało się zapisać udostępnienia — magazyn plików jest niedostępny. Spróbuj ponownie później.");

	/// <summary>The match has no stored demo timeline yet.</summary>
	public static Error TimelineNotFound => Error.NotFound(
		"MatchAnalysis.TimelineNotFound",
		"Ten mecz nie ma jeszcze osi czasu — dołącz demkę, aby ją utworzyć.");

	/// <summary>The stored timeline couldn't be read back from object storage.</summary>
	public static Error TimelineUnavailable => Error.Failure(
		"MatchAnalysis.TimelineUnavailable",
		"Nie udało się wczytać osi czasu meczu z magazynu plików. Spróbuj ponownie później.");

	/// <summary>The match has a timeline row, but the store confirms its file is gone — repeating will not help.</summary>
	public static Error TimelineFileMissing => Error.NotFound(
		"MatchAnalysis.TimelineFileMissing",
		"Pliku osi czasu tego meczu nie ma w magazynie plików — dołącz demkę ponownie, aby go odtworzyć.");

	/// <summary>The timeline has no round with the requested number.</summary>
	public static Error RoundNotFound => Error.NotFound(
		"MatchAnalysis.RoundNotFound",
		"Ta demka nie zawiera rundy o podanym numerze.");

	/// <summary>The parsed timeline couldn't be written to object storage / the database.</summary>
	public static Error TimelineSaveFailed => Error.Failure(
		"MatchAnalysis.TimelineSaveFailed",
		"Demka została przeanalizowana, ale nie udało się zapisać osi czasu meczu. Spróbuj ponownie później.");
}
