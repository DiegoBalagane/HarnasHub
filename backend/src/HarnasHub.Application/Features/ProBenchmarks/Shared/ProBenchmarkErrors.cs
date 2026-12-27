#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>Domain errors of the pro reference values.</summary>
public static class ProBenchmarkErrors
{
	#region Public Methods

	/// <summary>The secret that links players across demos is gone while demos hashed with it remain.</summary>
	public static Error PlayerKeyMissing() => Error.Failure(
		"ProBenchmarks.PlayerKeyMissing",
		"Brak klucza graczy w magazynie plików. Usuń demki pro z wartościami odniesienia i wgraj je ponownie.");

	/// <summary>Another recalculation of the values held the lock for longer than the wait limit.</summary>
	public static Error RecalculationBusy() => Error.Conflict(
		"ProBenchmarks.RecalculationBusy",
		"Trwa inne przeliczanie wartości z demek pro. Spróbuj ponownie za chwilę.");

	/// <summary>No such finished job of a pro demo.</summary>
	public static Error FailedJobNotFound() => Error.NotFound("ProBenchmarks.FailedJobNotFound", "Nie znaleziono tego wpisu.");

	#endregion
}
