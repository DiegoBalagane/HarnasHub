#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;

/// <summary>Handles <see cref="ExportInsightRatingsQuery"/>.</summary>
public class ExportInsightRatingsHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<ExportInsightRatingsHandler> logger)
	: IRequestHandler<ExportInsightRatingsQuery, ErrorOr<InsightTestSetDto>>
{
	#region Public Fields

	public const int MaxMatches = 50;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<InsightTestSetDto>> Handle(ExportInsightRatingsQuery request, CancellationToken cancellationToken)
	{
		// Every exported match needs its whole timeline in memory, so only the newest rated matches are taken.
		var matches = await dbContext.MatchResults.AsNoTracking()
			.Where(m => dbContext.MatchInsightRatings.Any(r => r.MatchResultId == m.Id))
			.OrderByDescending(m => m.PlayedAtUtc)
			.Take(MaxMatches)
			.ToListAsync(cancellationToken);
		matches.Reverse();
		var matchIds = matches.Select(m => m.Id).ToList();
		var ratings = await dbContext.MatchInsightRatings.AsNoTracking()
			.Where(r => matchIds.Contains(r.MatchResultId))
			.OrderBy(r => r.CreatedAtUtc)
			.ToListAsync(cancellationToken);

		var timelines = await MatchTimelineLoader.LoadManyRawAsync(dbContext, fileStorage, logger, matches, cancellationToken);

		var anonymizer = await BuildAnonymizerAsync(timelines.Values, cancellationToken);
		var raters = ratings.Select(r => r.RatedByUserId).Distinct()
			.Select((id, index) => (id, Alias: $"rater-{index + 1}"))
			.ToDictionary(r => r.id, r => r.Alias);
		var byMatch = ratings.ToLookup(r => r.MatchResultId);

		var exported = new List<TestSetMatchDto>();
		var libraries = new Dictionary<MapName, IReadOnlyList<LibraryNade>>();
		foreach (var match in matches)
		{
			var timeline = timelines.TryGetValue(match.Id, out var loaded)
				? MatchTimelineMapper.Map(loaded.Stored, loaded.OurTeam.ToList())
				: null;
			var built = loaded is null ? null : await BuildAiInputAsync(loaded, libraries, cancellationToken);
			exported.Add(new TestSetMatchDto(
				$"match-{exported.Count + 1:D3}",
				timeline?.MapName,
				timeline?.Rounds.Select(ToRound).ToList(),
				built?.Input,
				byMatch[match.Id].Where(r => r.InsightCode is not null).Select(r => ToRating(r, raters[r.RatedByUserId], built, anonymizer)).ToList(),
				byMatch[match.Id].Where(r => r.InsightCode is null)
					.Select(r => new TestSetFindingDto(raters[r.RatedByUserId], r.RulesVersion, anonymizer.Scrub(r.Comment ?? ""), r.Importance))
					.ToList()));
		}

		return new InsightTestSetDto(2, exported);
	}

	#endregion

	#region Private Methods

	// Null when our team is unknown, so opponents are never exported as players.
	private async Task<AiMatchInputResult?> BuildAiInputAsync(
		LoadedMatchTimeline loaded, Dictionary<MapName, IReadOnlyList<LibraryNade>> libraries, CancellationToken cancellationToken)
	{
		IReadOnlyList<LibraryNade> library = [];
		if (loaded.Stored.Timeline.MapName is { } map && !libraries.TryGetValue(map, out library!))
		{
			library = libraries[map] = await LibraryNadeLoader.LoadAsync(dbContext, map, cancellationToken);
		}

		var built = AiMatchInputBuilder.Build(loaded.Stored, loaded.OurTeam, library, Random.Shared);
		return built.Input.Players.Count > 0 ? built : null;
	}

	// The rating doesn't store the player, but the code is a hash of the player, type and text.
	private static string? FindPlayer(MatchInsightRating rating, AiMatchInputResult? built) => built?.SteamIds
		.FirstOrDefault(p => new[] { "improve", "keep" }.Any(type =>
			AiFindingKey.Create(p.Value.ToString(), type, rating.InsightDetail ?? "") == rating.InsightCode)).Key;

	private static TestSetRoundDto ToRound(MatchRoundDto round) => new(
		round.Number,
		round.OurSide,
		round.WeWon,
		round.OurEconomy?.BuyType,
		round.OpponentEconomy?.BuyType,
		round.Bomb is not null,
		round.Kills.Where(k => k.IsOpening && k.ByUs is not null)
			.Select(k => new TestSetOpeningDto(k.ByUs!.Value, k.KillerZone, k.VictimZone))
			.ToList());

	private static TestSetRatingDto ToRating(
		MatchInsightRating r, string rater, AiMatchInputResult? built, FreeTextAnonymizer anonymizer) => new(
		rater,
		// AI codes hash the SteamID, so they are not exported.
		r.InsightCode!.StartsWith(AiFindingKey.Prefix, StringComparison.Ordinal) ? "ai-finding" : r.InsightCode,
		FindPlayer(r, built),
		r.RulesVersion, r.InsightTone, r.InsightTitle, r.InsightDetail, r.InsightSampleSize,
		r.Verdict!.Value, r.Importance, r.Comment is null ? null : anonymizer.Scrub(r.Comment));

	// Names from every source the app has, since a comment may mention someone who did not play in that match.
	private async Task<FreeTextAnonymizer> BuildAnonymizerAsync(IEnumerable<LoadedMatchTimeline> timelines, CancellationToken cancellationToken)
	{
		var users = await dbContext.Users
			.Select(u => new { u.InGameNickname, u.DisplayName, u.FaceitNickname })
			.ToListAsync(cancellationToken);
		var players = users.SelectMany(u => new[] { u.InGameNickname, u.DisplayName, u.FaceitNickname })
			.Concat(await dbContext.PlayerMatchStats.Select(s => s.DemoPlayerName).Distinct().ToListAsync(cancellationToken))
			.Concat(await dbContext.FaceitPlayers.Select(p => p.Nickname).Distinct().ToListAsync(cancellationToken))
			.Concat(timelines.SelectMany(t => TimelinePlayerNames.Collect(t.Stored.Timeline).Values))
			.ToList();
		var opponents = await dbContext.MatchResults.Select(m => m.Opponent).Distinct().ToListAsync(cancellationToken);

		return new FreeTextAnonymizer(players, opponents);
	}

	#endregion
}
