#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>Domain errors of the round model.</summary>
public static class RoundModelErrors
{
	#region Public Methods

	/// <summary>The stored model cannot be read.</summary>
	public static Error InvalidModel() =>
		Error.Validation("RoundModel.InvalidModel", "Nie można odczytać zapisanego modelu.");

	/// <summary>The stored model was trained on a different feature list.</summary>
	public static Error FeatureVersionMismatch() =>
		Error.Validation("RoundModel.FeatureVersionMismatch", "Ten model powstał w starszej wersji aplikacji. Wytrenuj go ponownie.");

	/// <summary>No object storage, so demos cannot be uploaded or read.</summary>
	public static Error StorageNotConfigured() => Error.Failure(
		"RoundModel.StorageNotConfigured", "Magazyn plików nie jest skonfigurowany — wgrywanie demek i trening są niedostępne.");

	/// <summary>The file could not be read as a CS2 demo.</summary>
	public static Error InvalidDemoFile() => Error.Validation(
		"RoundModel.InvalidDemoFile", "Nie udało się odczytać pliku jako demki CS2 albo demka nie zawiera rozegranych rund.");

	/// <summary>The demo has no round the model could learn from.</summary>
	public static Error NoUsableRounds() => Error.Validation(
		"RoundModel.NoUsableRounds",
		"Demka nie ma ani jednej rundy do nauki (potrzebne 5 na 5, zwycięzca, ekonomia i pozycje graczy).");

	/// <summary>The timeline could not be saved.</summary>
	public static Error SaveFailed() => Error.Failure(
		"RoundModel.SaveFailed", "Nie udało się zapisać demki. Spróbuj ponownie później.");

	/// <summary>No such training demo.</summary>
	public static Error DemoNotFound() => Error.NotFound("RoundModel.DemoNotFound", "Nie znaleziono tej demki.");

	/// <summary>No such model version.</summary>
	public static Error VersionNotFound() => Error.NotFound("RoundModel.VersionNotFound", "Nie znaleziono tej wersji modelu.");

	/// <summary>The version did not meet every condition.</summary>
	public static Error VersionNotPassed() => Error.Conflict(
		"RoundModel.VersionNotPassed", "Tej wersji nie można włączyć, bo nie spełniła warunków na meczach testowych.");

	/// <summary>The version was fitted on our matches too, which is no longer done.</summary>
	public static Error LearnedFromOwnMatches() => Error.Conflict(
		"RoundModel.LearnedFromOwnMatches",
		"Ta wersja uczyła się także na naszych meczach. Wytrenuj nową, tylko na demkach pro.");

	/// <summary>Another change of the active version happened at the same time.</summary>
	public static Error ActivationConflict() => Error.Conflict(
		"RoundModel.ActivationConflict", "Ktoś w tym samym czasie zmienił włączoną wersję. Odśwież i spróbuj ponownie.");

	/// <summary>Too few matches or rounds to train.</summary>
	public static Error NotEnoughData() => Error.Conflict(
		"RoundModel.NotEnoughData",
		$"Za mało danych: potrzeba {RoundModelThresholds.MinimumMatches} meczów i {RoundModelThresholds.MinimumRounds} rund.");

	/// <summary>A training is already running in this process.</summary>
	public static Error TrainingBusy() => Error.Conflict("RoundModel.TrainingBusy", "Trening już trwa.");

	/// <summary>So many timelines cannot be read that the result would not describe the data.</summary>
	public static Error TooManyUnreadable() => Error.Failure(
		"RoundModel.TooManyUnreadable",
		"Nie udało się odczytać zbyt wielu meczów z magazynu plików. Wersji nie zapisano — spróbuj ponownie.");

	/// <summary>The newest version's remembered split cannot be read.</summary>
	public static Error DamagedSplit() => Error.Failure(
		"RoundModel.DamagedSplit",
		"Nie można odczytać podziału meczów z ostatniej wersji. Trening przerwano, żeby mecze testowe nie trafiły do nauki.");

	#endregion
}
