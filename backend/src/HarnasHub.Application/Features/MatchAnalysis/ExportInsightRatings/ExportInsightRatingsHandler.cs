#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;

/// <summary>Handles <see cref="ExportInsightRatingsQuery"/>.</summary>
public class ExportInsightRatingsHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<ExportInsightRatingsHandler> logger)
	: IRequestHandler<ExportInsightRatingsQuery, ErrorOr<InsightTestSetDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<InsightTestSetDto>> Handle(ExportInsightRatingsQuery request, CancellationToken cancellationToken)
	{
		var ratings = await dbContext.MatchInsightRatings.OrderBy(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
		var matchIds = ratings.Select(r => r.MatchResultId).Distinct().ToList();
		var matches = await dbContext.MatchResults
			.Where(m => matchIds.Contains(m.Id))
			.OrderBy(m => m.PlayedAtUtc)
			.ToListAsync(cancellationToken);

		var timelines = new Dictionary<Guid, LoadedMatchTimeline>();
		foreach (var match in matches)
		{
			var loaded = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, match.Id, cancellationToken);
			if (!loaded.IsError)
			{
				timelines[match.Id] = loaded.Value;
			}
		}

		var anonymizer = await BuildAnonymizerAsync(timelines.Values, cancellationToken);
		var raters = ratings.Select(r => r.RatedByUserId).Distinct()
			.Select((id, index) => (id, Alias: $"rater-{index + 1}"))
			.ToDictionary(r => r.id, r => r.Alias);
		var byMatch = ratings.ToLookup(r => r.MatchResultId);

		var exported = new List<TestSetMatchDto>();
		foreach (var match in matches)
		{
			var timeline = timelines.TryGetValue(match.Id, out var loaded)
				? MatchTimelineMapper.Map(loaded.Stored, loaded.OurTeam.ToList())
				: null;
			var built = loaded is null ? null : await BuildAiInputAsync(loaded, cancellationToken);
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
	private async Task<AiMatchInputResult?> BuildAiInputAsync(LoadedMatchTimeline loaded, CancellationToken cancellationToken)
	{
		var library = await LibraryNadeLoader.LoadAsync(dbContext, loaded.Stored.Timeline.MapName, cancellationToken);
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
		var users = await dbContext.Users.ToListAsync(cancellationToken);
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
