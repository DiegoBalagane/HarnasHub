#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>The version switched on today. <paramref name="OwnTestMatches"/> says how many of our matches it was tested on.</summary>
public record ActiveRoundModel(Guid VersionId, int Number, RoundWinModel Model, int OwnTestMatches)
{
	#region Public Methods

	/// <summary>Null when no version is active or the active one can no longer be used (other features, damaged data) —
	/// the feature is then off.</summary>
	public static async Task<ActiveRoundModel?> LoadAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken)
	{
		var version = await dbContext.RoundModelVersions.AsNoTracking().FirstOrDefaultAsync(v => v.IsActive, cancellationToken);
		if (version?.ModelJson is null || RoundWinModel.FromJson(version.ModelJson) is not { IsError: false } model)
		{
			return null;
		}

		return new ActiveRoundModel(version.Id, version.Number, model.Value, ReadEvaluation(version.EvaluationJson)?.TestOwnMatches ?? 0);
	}

	/// <summary>The stored test results; null when they cannot be read.</summary>
	public static ModelEvaluation? ReadEvaluation(string json)
	{
		try
		{
			return JsonSerializer.Deserialize<ModelEvaluation>(json, RoundModelJson.Options);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	#endregion
}
