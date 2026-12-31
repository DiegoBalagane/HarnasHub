#region Usings

using HarnasHub.Application.Features.MatchAnalysis.GetMatchSummary;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Database;
using HarnasHub.Tests.Application.Features.MatchAnalysis.GetMatchTimeline;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.GetMatchSummary;

/// <summary>The summary handler: which ratings count, and its failure and fallback answers.</summary>
public class GetMatchSummaryHandlerTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_count_the_verdicts_given_to_other_matches()
	{
		var match = await SeedStrengthAsync();
		var other = Guid.NewGuid();
		// Two people rating one insight are two verdicts, and an older rules version still counts.
		Rate(other, "full-buy-t", InsightVerdict.Accurate);
		Rate(other, "full-buy-t", InsightVerdict.Accurate);
		Rate(other, "full-buy-t", InsightVerdict.Inaccurate, rulesVersion: 0);
		Rate(Guid.NewGuid(), "full-buy-t", InsightVerdict.Irrelevant);
		Rate(match.Id, "full-buy-t", InsightVerdict.Irrelevant);
		Rate(other, "ai-abc", InsightVerdict.Accurate);
		Rate(other, null, null);
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await Handler().Handle(new GetMatchSummaryQuery(match.Id), CancellationToken.None);

		var counted = await InsightRatingHistory.LoadAsync(_db, match.Id, CancellationToken.None);
		Assert.Equal("full-buy-t", Assert.Single(counted.Keys));
		var strength = Assert.Single(result.Value.WentWell, i => i.Code == "full-buy-t");
		Assert.Equal(new InsightRatingTally(2, 1, 1), strength.Ratings);
		Assert.Equal(1, strength.Weight);
		Assert.Equal([2, 3, 4, 5], strength.Rounds);
		Assert.Equal(ProVerdict.Better, strength.Comparison!.Verdict);
		Assert.Contains(result.Value.Comparisons, c => c.Code == "full-buy-t");
		Assert.Equal(ProStatusKind.Map, result.Value.ProStatus!.Status);
		Assert.Equal("Wygrane rundy: 4 z 4 (T: 4 z 4).", result.Value.Overview);
	}

	[Fact]
	public async Task Should_say_when_our_team_is_unknown()
	{
		// No stored team, no roster and a score neither side of the demo reached.
		var match = await GetMatchTimelineHandlerTests.SeedAsync(_db, _storage, [], ourScore: 5, opponentScore: 5);

		var result = await Handler().Handle(new GetMatchSummaryQuery(match.Id), CancellationToken.None);

		Assert.Equal(MatchSummaryStatus.TeamUnknown, result.Value.Status);
		Assert.Empty(result.Value.WentWell);
		Assert.Empty(result.Value.WentBadly);
	}

	[Fact]
	public async Task Should_propagate_a_missing_timeline()
	{
		var match = MatchTimelineFactory.Result();
		_db.MatchResults.Add(match);
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await Handler().Handle(new GetMatchSummaryQuery(match.Id), CancellationToken.None);

		Assert.Equal("MatchAnalysis.TimelineNotFound", result.FirstError.Code);
	}

	// The in-memory database accepts queries PostgreSQL cannot run, so the SQL is generated for the real provider.
	[Fact]
	public void The_rating_count_translates_to_PostgreSql()
	{
		var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql("Host=unused").Options;
		using var context = new ApplicationDbContext(options);

		var sql = InsightRatingHistory.Query(context, Guid.NewGuid()).ToQueryString();

		Assert.Contains("GROUP BY", sql);
		Assert.Contains("'ai-%'", sql);
	}

	#endregion

	#region Private Methods

	// Four full buys won on T, clearly above the stored pro value.
	private async Task<MatchResult> SeedStrengthAsync()
	{
		var match = MatchTimelineFactory.Result(4, 0);
		_db.MatchResults.Add(match);
		_db.ProTeamBenchmarks.Add(ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5));
		await _db.SaveChangesAsync(CancellationToken.None);

		int[] numbers = [2, 3, 4, 5];
		var timeline = MatchTimelineFactory.Timeline(
			numbers.Select(n => MatchTimelineFactory.Round(n, MapSide.T)).ToList(),
			numbers.Select(n => MatchTimelineFactory.Economy(n, 5000, 5000)).ToList());
		await MatchTimelineAttacher.AttachAsync(_db, _storage, match.Id, timeline,
			DemoTimelineSerializer.CurrentParserVersion, DemoTimelineFactory.TeamA, CancellationToken.None);
		return match;
	}

	private GetMatchSummaryHandler Handler() => new(_db, _storage, NullLogger<GetMatchSummaryHandler>.Instance);

	private void Rate(Guid matchId, string? code, InsightVerdict? verdict, int rulesVersion = 1) =>
		_db.MatchInsightRatings.Add(new MatchInsightRating
		{
			Id = Guid.NewGuid(),
			MatchResultId = matchId,
			InsightCode = code,
			Verdict = verdict,
			RulesVersion = rulesVersion,
			RatedByUserId = Guid.NewGuid()
		});

	#endregion
}
