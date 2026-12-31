#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>The version switched on today. <paramref name="OwnTestMatches"/> says how many of our matches it was checked
/// on, <paramref name="OwnMatchesWarning"/> that it did worse on them than the plain table, and
/// <paramref name="LearnedFromOwnMatches"/> that it is an older version fitted on our matches too.</summary>
public record ActiveRoundModel(
	Guid VersionId,
	int Number,
	RoundWinModel Model,
	int OwnTestMatches,
	bool OwnMatchesWarning,
	bool LearnedFromOwnMatches)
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

		var evaluation = ReadEvaluation(version.EvaluationJson);
		return new ActiveRoundModel(
			version.Id,
			version.Number,
			model.Value,
			evaluation?.TestOwnMatches ?? 0,
			evaluation?.Criteria.Any(c => c.Check == GateCheck.OwnMatches && c.Status == GateStatus.Warning) ?? false,
			version.OwnMatchCount > 0);
	}

	/// <summary>The stored test results; null when they cannot be read or lack the conditions.</summary>
	public static ModelEvaluation? ReadEvaluation(string json)
	{
		try
		{
			return JsonSerializer.Deserialize<ModelEvaluation>(json, RoundModelJson.Options) is
			{ Criteria: not null, Calibration: not null } evaluation
				? evaluation
				: null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	#endregion
}
