#region Usings

using System.Security.Cryptography;
using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>What the generate and read handlers share: the current input of a match, its fingerprint and the DTO mapping.</summary>
public static class AiReportSource
{
	#region Public Methods

	/// <summary>Loads the match and builds its pseudonymised input, or the timeline loader's error.</summary>
	public static async Task<ErrorOr<AiSource>> LoadAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		string generatorVersion,
		Guid matchResultId,
		CancellationToken cancellationToken)
	{
		var loaded = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		if (loaded.IsError)
		{
			return loaded.Errors;
		}

		var (stored, ourTeam) = (loaded.Value.Stored, loaded.Value.OurTeam);
		var library = await LibraryNadeLoader.LoadAsync(dbContext, stored.Timeline.MapName, cancellationToken);
		var built = AiMatchInputBuilder.Build(stored, ourTeam, library, Random.Shared);
		var names = AnalysisContext.Create(stored.Timeline, ourTeam);

		// Seeded so the same data always hashes the same, unlike the random pseudonyms that are sent.
		var canonical = AiMatchInputBuilder.Build(stored, ourTeam, library, new Random(0)).Input;
		var fingerprint = generatorVersion + ":" + Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(canonical)));

		return new AiSource(built, fingerprint, names);
	}

	/// <summary>The stored report with current player names.</summary>
	public static AiInsightReportDto ToDto(StoredAiReport report, AnalysisContext names, IEnumerable<long> players) => new(
		AiInsightStatus.Ready,
		report.GeneratedAtUtc,
		report.RejectedCount,
		report.Findings
			.Select(f => new AiFindingDto(f.SteamId64.ToString(), names.Name(f.SteamId64), f.Type, f.Text, f.Metrics, f.Rounds, f.Confidence))
			.OrderBy(f => f.PlayerName, StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Type, StringComparer.Ordinal)
			.ToList())
	{
		Players = ToPlayers(names, players)
	};

	/// <summary>Our players of a match with their current names, ordered by name.</summary>
	public static IReadOnlyList<AiPlayerDto> ToPlayers(AnalysisContext names, IEnumerable<long> players) => players
		.Select(steamId => new AiPlayerDto(steamId.ToString(), names.Name(steamId)))
		.OrderBy(p => p.PlayerName, StringComparer.OrdinalIgnoreCase)
		.ToList();

	#endregion
}

/// <summary>Current input of a match, the fingerprint a stored report must have and the name lookup.</summary>
public record AiSource(AiMatchInputResult Built, string Fingerprint, AnalysisContext Names);
