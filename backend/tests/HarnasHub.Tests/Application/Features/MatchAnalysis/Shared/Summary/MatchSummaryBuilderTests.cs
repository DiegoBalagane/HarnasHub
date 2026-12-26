#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using HarnasHub.Core.Enums;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>Ranking, limits, exercises and the overview sentence of the summary.</summary>
public class MatchSummaryBuilderTests
{
	#region Public Methods

	[Fact]
	public void Should_rank_by_the_supporting_rounds_without_ratings()
	{
		var summary = Build(PlanExample());

		Assert.Equal(["post-plant", "buy-force", "pistols"], Codes(summary.WentBadly));
		Assert.All(summary.WentBadly, i => Assert.Equal((1.0, 0), (i.Weight, i.Ratings.Total)));
		Assert.Equal([6, 7, 8, 9, 10], summary.WentBadly[0].Rounds);
	}

	[Fact]
	public void Should_reorder_by_the_ratings_of_each_type()
	{
		var summary = Build(PlanExample(), new()
		{
			["post-plant"] = new(2, 6, 0),
			["pistols"] = new(8, 2, 0)
		});

		Assert.Equal(["buy-force", "pistols", "post-plant"], Codes(summary.WentBadly));
		Assert.Equal(new InsightRatingTally(8, 2, 0), summary.WentBadly[1].Ratings);
	}

	[Fact]
	public void Should_not_let_a_single_rating_overturn_a_clearly_stronger_insight()
	{
		var summary = Build(PlanExample(), new() { ["buy-force"] = new(1, 0, 0) });

		Assert.Equal(["post-plant", "buy-force", "pistols"], Codes(summary.WentBadly));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Should_break_ties_by_sample_size_then_code(bool reversed)
	{
		// post-plant: 2 lost of 3 planted; pistols and retakes: 2 lost of 2 each.
		List<MatchRoundDto> rounds =
		[
			Round(1, won: false),
			Round(2, won: false, bomb: true),
			Round(3, won: false, bomb: true),
			Round(4, won: true, bomb: true),
			Round(13, won: false),
			Round(14, won: false, side: MapSide.CT, bomb: true),
			Round(15, won: false, side: MapSide.CT, bomb: true)
		];
		if (reversed)
		{
			rounds.Reverse();
		}

		var summary = Build(rounds);

		Assert.Equal(["post-plant", "pistols", "retakes"], Codes(summary.WentBadly));
	}

	[Fact]
	public void Should_cap_both_lists_and_the_exercises()
	{
		var badly = Build(EveryRule(won: false));
		var well = Build(EveryRule(won: true));

		Assert.Equal(MatchSummaryBuilder.MaxPerList, badly.WentBadly.Count);
		Assert.Equal(MatchSummaryBuilder.MaxPerList, well.WentWell.Count);
		Assert.Empty(well.WentBadly);
		Assert.Empty(well.Practice);
		Assert.Equal(MatchSummaryBuilder.MaxPractice, badly.Practice.Count);
	}

	[Fact]
	public void Should_suggest_one_exercise_per_topic()
	{
		// Four openings lost on T in one zone: opening-zone, opening-t and entry-player are all about first duels.
		var rounds = Enumerable.Range(2, 4).Select(n => Round(n, won: false, lostOpeningIn: "Mid")).ToList();

		var summary = Build(rounds);

		Assert.Equal(3, summary.WentBadly.Count);
		var practice = Assert.Single(summary.Practice);
		Assert.Equal("Pierwsze pojedynki", practice.Title);
		Assert.Equal(summary.WentBadly[0].Title, practice.InsightTitle);
		Assert.Equal([2, 3, 4, 5], practice.Rounds);
	}

	[Fact]
	public void Should_list_lost_eco_rounds_without_an_exercise()
	{
		var summary = Build(Enumerable.Range(2, 3).Select(n => Round(n, won: false, buy: BuyType.Eco)).ToList());

		Assert.Equal(["buy-eco"], Codes(summary.WentBadly));
		Assert.Empty(summary.Practice);
	}

	[Fact]
	public void Should_leave_neutral_insights_out()
	{
		// Post-plant at 3 of 5 is neither a strength nor a problem.
		var summary = Build(Enumerable.Range(2, 5).Select(n => Round(n, won: n <= 4, bomb: true)).ToList());

		Assert.Empty(summary.WentWell);
		Assert.Empty(summary.WentBadly);
		Assert.Empty(summary.Practice);
	}

	[Fact]
	public void Should_state_the_rounds_won_on_each_side()
	{
		var summary = Build([Round(2, won: true), Round(3, won: false), Round(14, won: true, side: MapSide.CT)]);

		Assert.Equal(MatchSummaryStatus.Ready, summary.Status);
		Assert.Equal("Wygrane rundy: 2 z 3 (T: 1 z 2, CT: 1 z 1).", summary.Overview);
		Assert.Equal(MatchInsightRules.Version, summary.RulesVersion);
	}

	[Fact]
	public void Should_skip_a_side_without_rounds_and_the_sentence_without_any()
	{
		Assert.Equal("Wygrane rundy: 1 z 1 (CT: 1 z 1).", Build([Round(2, won: true, side: MapSide.CT)]).Overview);
		Assert.Null(Build([]).Overview);
	}

	[Fact]
	public void Should_return_nothing_when_our_team_is_unknown()
	{
		var timeline = new MatchTimelineDto("de_mirage", true, false, 1, PlanExample());

		var summary = MatchSummaryBuilder.Build(timeline, new Dictionary<string, InsightRatingTally>());

		Assert.Equal(MatchSummaryStatus.TeamUnknown, summary.Status);
		Assert.Null(summary.Overview);
		Assert.Empty(summary.WentWell);
		Assert.Empty(summary.WentBadly);
		Assert.Empty(summary.Practice);
	}

	#endregion

	#region Private Methods

	// Two lost pistols, four lost force buys and five lost rounds after our plant.
	private static List<MatchRoundDto> PlanExample() =>
	[
		Round(1, won: false),
		.. Enumerable.Range(2, 4).Select(n => Round(n, won: false, buy: BuyType.Force)),
		.. Enumerable.Range(6, 5).Select(n => Round(n, won: false, bomb: true)),
		Round(13, won: false)
	];

	// Enough rounds for more than five rules to speak, all won or all lost.
	private static List<MatchRoundDto> EveryRule(bool won) =>
	[
		Round(1, won),
		.. Enumerable.Range(2, 3).Select(n => Round(n, won, buy: BuyType.Eco)),
		.. Enumerable.Range(5, 3).Select(n => Round(n, won, buy: BuyType.SemiEco)),
		.. Enumerable.Range(8, 3).Select(n => Round(n, won, buy: BuyType.Force, opponentBuy: BuyType.Eco, bomb: true)),
		Round(13, won),
		.. Enumerable.Range(14, 4).Select(n => Round(n, won, side: MapSide.CT, buy: BuyType.Full, bomb: true))
	];

	private static MatchRoundDto Round(
		int number, bool won, MapSide side = MapSide.T, BuyType? buy = null, BuyType? opponentBuy = null, bool bomb = false,
		string? lostOpeningIn = null) =>
		new(number, null, side, won, 0, 0, DemoRoundEndReason.Elimination, null,
			buy is null ? null : new MatchTeamEconomyDto(side, 0, 0, 5, buy.Value),
			opponentBuy is null ? null : new MatchTeamEconomyDto(side, 0, 0, 5, opponentBuy.Value),
			bomb ? new MatchBombDto(null, 40f, null, false, null, null) : null,
			lostOpeningIn is null ? [] : [LostOpening(side, lostOpeningIn)]);

	private static MatchKillDto LostOpening(MapSide side, string zone) =>
		new(10f, "enemy", "3", null, "ours", "1", side, null, "ak47", false, false, false, false, false, true, false,
			false, null, zone, null, null, null, null);

	private static MatchSummaryDto Build(IReadOnlyList<MatchRoundDto> rounds, Dictionary<string, InsightRatingTally>? ratings = null) =>
		MatchSummaryBuilder.Build(new MatchTimelineDto("de_mirage", true, true, 1, rounds), ratings ?? []);

	private static IEnumerable<string> Codes(IReadOnlyList<SummaryInsightDto> insights) => insights.Select(i => i.Code);

	#endregion
}
