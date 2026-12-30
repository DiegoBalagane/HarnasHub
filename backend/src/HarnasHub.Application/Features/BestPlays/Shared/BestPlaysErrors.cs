#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Domain errors of the best-plays engine.</summary>
public static class BestPlaysErrors
{
	#region Public Methods

	/// <summary>No object storage, so no demo can be read.</summary>
	public static Error StorageNotConfigured() => Error.Failure(
		"BestPlays.StorageNotConfigured", "Magazyn plików nie jest skonfigurowany — nie można odczytać demek.");

	/// <summary>Something unexpected failed while generating.</summary>
	public static Error GenerationFailed() => Error.Failure(
		"BestPlays.GenerationFailed", "Nie udało się wygenerować propozycji. Spróbuj ponownie.");

	/// <summary>The demo of a shown round was deleted after the result was made.</summary>
	public static Error DemoNotFound() => Error.NotFound(
		"BestPlays.DemoNotFound", "Tej demki pro nie ma już w bibliotece. Wygeneruj wynik jeszcze raz.");

	#endregion
}
