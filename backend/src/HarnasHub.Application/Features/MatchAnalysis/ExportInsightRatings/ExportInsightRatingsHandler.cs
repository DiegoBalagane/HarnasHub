#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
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
		foreach (var match in matches)
		{
			var timeline = timelines.TryGetValue(match.Id, out var loaded)
				? MatchTimelineMapper.Map(loaded.Stored, loaded.OurTeam.ToList())
				: null;
			exported.Add(new TestSetMatchDto(
				$"match-{exported.Count + 1:D3}",
				timeline?.MapName,
				timeline?.Rounds.Select(ToRound).ToList(),
				byMatch[match.Id].Where(r => r.InsightCode is not null).Select(r => ToRating(r, raters[r.RatedByUserId], anonymizer)).ToList(),
				byMatch[match.Id].Where(r => r.InsightCode is null)
					.Select(r => new TestSetFindingDto(raters[r.RatedByUserId], r.RulesVersion, anonymizer.Scrub(r.Comment ?? ""), r.Importance))
					.ToList()));
		}

		return new InsightTestSetDto(3, exported);
	}

	#endregion

	#region Private Methods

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

	private static TestSetRatingDto ToRating(MatchInsightRating r, string rater, FreeTextAnonymizer anonymizer) => new(
		rater,
		// Model finding codes hash the SteamID, so they are not exported.
		r.InsightCode!.StartsWith(InsightRatingHistory.ModelFindingPrefix, StringComparison.Ordinal) ? "ai-finding" : r.InsightCode,
		r.RulesVersion, r.InsightTone,
		// Rules name players in titles and details, so these are masked like the comments.
		r.InsightTitle is null ? null : anonymizer.Scrub(r.InsightTitle),
		r.InsightDetail is null ? null : anonymizer.Scrub(r.InsightDetail),
		r.InsightSampleSize,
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
			.Concat(timelines.SelectMany(t => t.DemoNames))
			.ToList();
		var opponents = await dbContext.MatchResults.Select(m => m.Opponent).Distinct().ToListAsync(cancellationToken);

		return new FreeTextAnonymizer(players, opponents);
	}

	#endregion
}
