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
		Error.Validation("RoundModel.FeatureVersionMismatch", "Model powstał dla innej wersji cech. Wytrenuj go ponownie.");

	#endregion
}
