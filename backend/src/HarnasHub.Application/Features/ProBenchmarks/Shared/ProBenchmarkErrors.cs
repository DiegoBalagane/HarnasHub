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

	/// <summary>No such finished job of a pro demo.</summary>
	public static Error FailedJobNotFound() => Error.NotFound("ProBenchmarks.FailedJobNotFound", "Nie znaleziono tego wpisu.");

	/// <summary>The role file can't be used.</summary>
	public static Error InvalidRoleFile(string description) => Error.Validation("ProBenchmarks.InvalidRoleFile", description);

	/// <summary>Saving the values or roles failed.</summary>
	public static Error SaveFailed() => Error.Failure(
		"ProBenchmarks.SaveFailed", "Nie udało się zapisać zmian. Spróbuj ponownie później.");

	#endregion
}
