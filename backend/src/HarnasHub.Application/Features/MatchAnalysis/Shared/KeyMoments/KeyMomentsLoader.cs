#region Usings

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

/// <summary>The computed key moments of a match. Analysis and fingerprint are set only when the status is Ready.</summary>
public record KeyMomentsState(
	KeyMomentsStatus Status,
	KeyMomentsAnalysis? Analysis = null,
	string? Fingerprint = null,
	bool TestedOnOwnMatches = false,
	bool OwnMatchesWarning = false);

/// <summary>Computes a match's key moments from its stored timeline and the active model, shared by reading and approving.</summary>
public static class KeyMomentsLoader
{
	#region Public Methods

	/// <summary>The state of the match, or an error for a missing match or an unreadable timeline.</summary>
	public static async Task<ErrorOr<KeyMomentsState>> LoadAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Guid matchResultId,
		CancellationToken cancellationToken)
	{
		var model = await ActiveRoundModel.LoadAsync(dbContext, cancellationToken);
		if (model is null)
		{
			return new KeyMomentsState(KeyMomentsStatus.Hidden);
		}

		var loaded = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		if (loaded.IsError)
		{
			// No demo or no storage simply means there is no section.
			return loaded.FirstError == MatchAnalysisErrors.TimelineNotFound || loaded.FirstError == ResultErrors.StorageNotConfigured
				? new KeyMomentsState(KeyMomentsStatus.Hidden)
				: loaded.Errors;
		}

		var match = loaded.Value;
		if (match.OurTeam.Count == 0)
		{
			return new KeyMomentsState(KeyMomentsStatus.TeamUnknown);
		}

		if (match.Stored.Timeline.Positions.Count == 0)
		{
			return new KeyMomentsState(KeyMomentsStatus.NoPositions);
		}

		var analysis = KeyMomentsBuilder.Build(match.Stored.Timeline, match.OurTeam.ToHashSet(), model.Model.PredictTerroristWin);
		return analysis.RatedRounds == 0
			? new KeyMomentsState(KeyMomentsStatus.NoUsableRounds)
			: new KeyMomentsState(
				KeyMomentsStatus.Ready,
				analysis,
				Fingerprint(match, model, analysis),
				model.OwnTestMatches >= RoundModelThresholds.MinimumOwnTestMatches,
				model.OwnMatchesWarning);
	}

	#endregion

	#region Private Methods

	// Changes with the stored demo, the excluded players, our team, the model version and the computed content itself.
	private static string Fingerprint(LoadedMatchTimeline match, ActiveRoundModel model, KeyMomentsAnalysis analysis)
	{
		var source = JsonSerializer.Serialize(new
		{
			model.VersionId,
			match.Stored.ParserVersion,
			match.Stored.CreatedAtUtc,
			Excluded = match.Excluded.Select(p => p.SteamId64).Order(StringComparer.Ordinal),
			OurTeam = match.OurTeam.Order(),
			analysis
		});

		return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
	}

	#endregion
}
