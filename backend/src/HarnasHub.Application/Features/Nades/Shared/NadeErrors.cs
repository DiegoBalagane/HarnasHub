using ErrorOr;

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Domain errors for the Nades feature slice.</summary>
public static class NadeErrors
{
	public static Error NotFound => Error.NotFound(
		"Nades.NotFound",
		"Nie znaleziono granatu.");

	public static Error NotYourEntry => Error.Forbidden(
		"Nades.NotYourEntry",
		"Możesz zmieniać i usuwać tylko własne wpisy (chyba że jesteś coachem/managerem).");

	public static Error VideoNotFound => Error.NotFound(
		"Nades.VideoNotFound",
		"Ten granat nie ma filmu.");

	public static Error StorageUnavailable => Error.Failure(
		"Nades.StorageUnavailable",
		"Magazyn plików nie jest skonfigurowany, więc filmy są niedostępne.");

	public static Error VideoUploadFailed => Error.Failure(
		"Nades.VideoUploadFailed",
		"Nie udało się zapisać filmu. Spróbuj ponownie.");

	public static Error InvalidVideo(string reason) => Error.Validation(
		"Nades.InvalidVideo",
		$"Ten plik nie może być filmem granatu: {reason}.");

	public static Error InvalidPoster(string reason) => Error.Validation(
		"Nades.InvalidPoster",
		$"Nieprawidłowa miniatura: {reason}.");

	public static Error TeamVideoLimit(long limitBytes) => Error.Validation(
		"Nades.TeamVideoLimit",
		$"Brak miejsca na filmy drużyny (limit {limitBytes / (1024 * 1024)} MB). Usuń któryś ze starszych filmów.");
}
