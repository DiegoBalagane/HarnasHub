#region Usings

using System.Text.Json;
using System.Text.Json.Serialization;
using ErrorOr;
using HarnasHub.Application.Features.RoundModel.Shared;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>A trained model: the chance that T wins the round from a given state, together with the frequency table it was
/// compared with.</summary>
public record RoundWinModel(int FeatureVersion, double L2, LogisticWeights Weights, FrequencyBaseline Baseline)
{
	#region Public Properties

	/// <summary>Whether this model was trained on the feature list the application computes today.</summary>
	[JsonIgnore]
	public bool IsCompatible => FeatureVersion == RoundFeatures.Version && Weights.Weights.Length == RoundFeatures.Names.Count;

	#endregion

	#region Public Methods

	/// <summary>T win probability: 1 or 0 once the rules decide the round, otherwise the model's estimate. Throws for an
	/// incompatible model, which must never have been loaded.</summary>
	public double PredictTerroristWin(RoundState state)
	{
		if (!IsCompatible)
		{
			throw new InvalidOperationException("The model was trained on a different feature version.");
		}

		return state.DecidedTerroristWin is { } decided
			? decided ? 1d : 0d
			: Weights.Predict(RoundFeatures.Create(state));
	}

	/// <summary>JSON form for storage.</summary>
	public string ToJson() => JsonSerializer.Serialize(this, RoundModelJson.Options);

	/// <summary>Reads a stored model, rejecting damaged data and other feature versions.</summary>
	public static ErrorOr<RoundWinModel> FromJson(string json)
	{
		RoundWinModel? model;
		try
		{
			model = JsonSerializer.Deserialize<RoundWinModel>(json, RoundModelJson.Options);
		}
		catch (JsonException)
		{
			return RoundModelErrors.InvalidModel();
		}

		if (model is not { Weights.Weights: not null, Baseline.Cells: not null })
		{
			return RoundModelErrors.InvalidModel();
		}

		return model.IsCompatible ? model : RoundModelErrors.FeatureVersionMismatch();
	}

	#endregion
}
