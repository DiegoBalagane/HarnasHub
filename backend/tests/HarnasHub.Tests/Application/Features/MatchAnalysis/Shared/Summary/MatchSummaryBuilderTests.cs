#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using Xunit;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.MatchTimelineFactory;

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

		Assert.Equal(["after-plant-t", "openings-t", "full-buy-t"], Codes(summary.WentBadly));
		Assert.All(summary.WentBadly, i => Assert.Equal((1.0, 0), (i.Weight, i.Ratings.Total)));
		Assert.All(summary.WentBadly, i => Assert.NotNull(i.Comparison));
		Assert.Equal([6, 7, 8, 9, 10, 11], summary.WentBadly[0].Rounds);
	}

	[Fact]
	public void Should_reorder_by_the_ratings_of_each_type()
	{
		var summary = Build(PlanExample(), ratings: new()
		{
			["after-plant-t"] = new(2, 6, 0),
			["openings-t"] = new(8, 2, 0)
		});

		Assert.Equal(["openings-t", "full-buy-t", "after-plant-t"], Codes(summary.WentBadly));
		Assert.Equal(new InsightRatingTally(8, 2, 0), summary.WentBadly[0].Ratings);
	}

	[Fact]
	public void Should_not_let_a_single_rating_overturn_a_clearly_stronger_insight()
	{
		var summary = Build(PlanExample(), ratings: new() { ["full-buy-t"] = new(1, 0, 0) });

		Assert.Equal(["after-plant-t", "openings-t", "full-buy-t"], Codes(summary.WentBadly));
	}

	[Fact]
	public void Should_put_behaviour_before_won_rounds_on_equal_scores()
	{
		// Five rounds back both: the lost opening duels and the two deaths a round nobody avenged.
		var numbers = Enumerable.Range(2, 5).ToList();
		var scenario = new Scenario(
			numbers.Select(n => Round(n, MapSide.CT)).ToList(),
			[],
			numbers.SelectMany(n => new[] { Kill(n, 3, 1, isOpening: true), Kill(n, 3, 2, seconds: 30) }).ToList());
		var pro = ProReferences.Of(
			ProReferences.Row(TeamMeasures.Openings, MapSide.T, 0.5), ProReferences.Row(TeamMeasures.Traded, MapSide.T, 0.25));

		var summary = Build(scenario, pro);

		Assert.Equal(["traded-t", "openings-t"], Codes(summary.WentBadly));
	}

	[Fact]
	public void Should_cap_both_lists_and_the_exercises()
	{
		var badly = Build(EveryRule(won: false), ProReferences.Rated(0.5));
		var well = Build(EveryRule(won: true), ProReferences.Rated(0.5));

		Assert.Equal(MatchSummaryBuilder.MaxPerList, badly.WentBadly.Count);
		Assert.Equal(MatchSummaryBuilder.MaxPerList, well.WentWell.Count);
		Assert.Empty(well.WentBadly);
		Assert.Empty(well.Practice);
		Assert.Equal(MatchSummaryBuilder.MaxPractice, badly.Practice.Count);
	}

	[Fact]
	public void Should_suggest_one_exercise_per_measure()
	{
		// Full buys lost on both sides are one thing to practise.
		int[] t = [2, 3, 4, 5];
		int[] ct = [14, 15, 16, 17];
		var scenario = new Scenario(
			t.Select(n => Round(n, MapSide.CT)).Concat(ct.Select(n => Round(n, MapSide.T, teamAOnT: false))).ToList(),
			t.Select(n => Economy(n, 5000, 5000)).Concat(ct.Select(n => Economy(n, 5000, 5000, teamAOnT: false))).ToList(),
			[]);

		var summary = Build(scenario);

		Assert.Equal(2, summary.WentBadly.Count);
		var practice = Assert.Single(summary.Practice);
		Assert.Equal("Pełny zakup", practice.Title);
		Assert.Equal(summary.WentBadly[0].Title, practice.InsightTitle);
		Assert.Equal(summary.WentBadly[0].Rounds, practice.Rounds);
	}

	[Fact]
	public void Should_leave_measures_one_match_cannot_judge_out_of_both_lists()
	{
		var scenario = new Scenario(
			Enumerable.Range(2, 3).Select(n => Round(n, MapSide.CT)).ToList(),
			Enumerable.Range(2, 3).Select(n => Economy(n, 600, 5000)).ToList(),
			[]);

		var summary = Build(scenario);

		Assert.Empty(summary.WentWell);
		Assert.Empty(summary.WentBadly);
		Assert.Empty(summary.Practice);
		Assert.Contains(summary.Comparisons, c => c.Code == "eco-t" && c.Verdict == ProVerdict.NoReference);
	}

	[Fact]
	public void Should_state_the_rounds_won_on_each_side()
	{
		var summary = Build(new Scenario(
			[Round(2, MapSide.T), Round(3, MapSide.CT), Round(14, MapSide.CT, teamAOnT: false)], [], []));

		Assert.Equal(MatchSummaryStatus.Ready, summary.Status);
		Assert.Equal("Wygrane rundy: 2 z 3 (T: 1 z 2, CT: 1 z 1).", summary.Overview);
		Assert.Equal(MatchInsightRules.Version, summary.RulesVersion);
	}

	[Fact]
	public void Should_skip_a_side_without_rounds()
	{
		var summary = Build(new Scenario([Round(14, MapSide.CT, teamAOnT: false)], [], []));

		Assert.Equal("Wygrane rundy: 1 z 1 (CT: 1 z 1).", summary.Overview);
	}

	[Fact]
	public void Should_say_there_is_nothing_to_compare_with_without_pro_values()
	{
		var summary = Build(PlanExample(), ProReference.Empty);

		Assert.Equal(ProStatusKind.None, summary.ProStatus!.Status);
		Assert.Empty(summary.WentWell);
		Assert.Empty(summary.WentBadly);
	}

	[Fact]
	public void Should_return_nothing_when_our_team_is_unknown()
	{
		var match = new LoadedMatchTimeline(Stored(Timeline(PlanExample().Rounds)), []);

		var summary = MatchSummaryBuilder.Build(match, ProReference.Empty, new Dictionary<string, InsightRatingTally>());

		Assert.Equal(MatchSummaryStatus.TeamUnknown, summary.Status);
		Assert.Null(summary.Overview);
		Assert.Empty(summary.WentWell);
		Assert.Empty(summary.WentBadly);
		Assert.Empty(summary.Practice);
	}

	#endregion

	#region Private Methods

	private static ProReference PlanPro() => ProReferences.Of(
		ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5),
		ProReferences.Row(TeamMeasures.FullBuy, MapSide.CT, 0.5),
		ProReferences.Row(TeamMeasures.Openings, MapSide.T, 0.5),
		ProReferences.Row(TeamMeasures.AfterPlant, MapSide.T, 0.5));

	// Four lost full buys, six lost rounds after our plant and five lost opening duels.
	private static Scenario PlanExample() => new(
		Enumerable.Range(2, 4).Select(n => Round(n, MapSide.CT))
			.Concat(Enumerable.Range(6, 6).Select(n => Round(n, MapSide.CT, plantSite: DemoBombSite.A)))
			.ToList(),
		Enumerable.Range(2, 4).Select(n => Economy(n, 5000, 5000))
			.Concat(Enumerable.Range(6, 6).Select(n => Economy(n, 3000, 5000)))
			.ToList(),
		Enumerable.Range(2, 5).Select(n => Kill(n, 3, 1, isOpening: true)).ToList());

	// Every round on a side goes the same way, with a plant, a full buy, an opening duel and two deaths or kills.
	private static Scenario EveryRule(bool won)
	{
		int[] t = [2, 3, 4, 5, 6];
		int[] ct = [14, 15, 16, 17, 18];
		var rounds = t.Select(n => Round(n, won ? MapSide.T : MapSide.CT, plantSite: DemoBombSite.A))
			.Concat(ct.Select(n => Round(n, won ? MapSide.CT : MapSide.T, teamAOnT: false, plantSite: DemoBombSite.A)))
			.ToList();
		var economy = t.Select(n => Economy(n, 5000, 5000))
			.Concat(ct.Select(n => Economy(n, 5000, 5000, teamAOnT: false)))
			.ToList();
		var kills = t.Concat(ct).SelectMany(n => won
				? new[] { Kill(n, 1, 3, isOpening: true, teamAOnT: n <= 12) }
				: [Kill(n, 3, 1, isOpening: true, teamAOnT: n <= 12), Kill(n, 3, 2, teamAOnT: n <= 12, seconds: 30)])
			.ToList();

		return new Scenario(rounds, economy, kills);
	}

	private static MatchSummaryDto Build(
		Scenario scenario, ProReference? pro = null, Dictionary<string, InsightRatingTally>? ratings = null) =>
		MatchSummaryBuilder.Build(
			new LoadedMatchTimeline(Stored(Timeline(scenario.Rounds, scenario.Economy, scenario.Kills)), DemoTimelineFactory.TeamA),
			pro ?? PlanPro(),
			ratings ?? []);

	private static IEnumerable<string> Codes(IReadOnlyList<SummaryInsightDto> insights) => insights.Select(i => i.Code);

	#endregion

	#region Private Types

	private sealed record Scenario(
		IReadOnlyList<DemoTimelineRound> Rounds,
		IReadOnlyList<DemoRoundEconomy> Economy,
		IReadOnlyList<DemoKill> Kills);

	#endregion
}
