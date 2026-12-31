#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using Xunit;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.MatchTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;

public class MatchInsightRulesTests
{
	#region Public Methods

	[Fact]
	public void Should_explain_itself_when_our_team_is_unknown()
	{
		var match = new LoadedMatchTimeline(Stored(Timeline([Round(1, MapSide.T)])), []);

		var insight = Assert.Single(MatchInsightRules.Build(match, ProReference.Empty));
		Assert.Equal("team-unknown", insight.Code);
	}

	[Fact]
	public void Should_give_no_tone_without_pro_values()
	{
		// Team A forces in rounds 2-4 against full buys and loses all of them.
		var rounds = new[] { 2, 3, 4 }.Select(n => Round(n, MapSide.CT)).ToList();
		var economy = new[] { 2, 3, 4 }.Select(n => Economy(n, 3000, 4500)).ToList();

		var result = Analyze(ProReference.Empty, rounds, economy);

		var force = Assert.Single(result.Insights, i => i.Code == "force");
		Assert.Equal("Force buye: 0 z 3", force.Title);
		Assert.Equal([2, 3, 4], force.Rounds);
		Assert.All(result.Insights, i => Assert.Equal(InsightTone.Neutral, i.Tone));
		Assert.All(result.Comparisons, c => Assert.Equal(ProVerdict.NoReference, c.Verdict));
	}

	[Theory]
	[InlineData(false, InsightTone.Negative, ProVerdict.Worse, "0 z 4")]
	[InlineData(true, InsightTone.Positive, ProVerdict.Better, "4 z 4")]
	public void Should_judge_a_full_buy_against_pro_teams(bool won, InsightTone tone, ProVerdict verdict, string count)
	{
		var result = Analyze(
			ProReferences.Of(ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5)), FullBuys(won), FullBuyEconomy());

		var insight = Assert.Single(result.Insights, i => i.Code == "full-buy-t");
		Assert.Equal((tone, $"Pełny zakup na T: {count}"), (insight.Tone, insight.Title));
		Assert.Equal([2, 3, 4, 5], insight.Rounds);
		Assert.Equal(verdict, insight.Comparison!.Verdict);
		Assert.StartsWith("Na pełnym zakupie po stronie T", insight.Detail);
		Assert.Equal(verdict == ProVerdict.Worse, insight.Comparison.Action is not null);
	}

	[Fact]
	public void Should_say_nothing_when_the_difference_may_be_chance()
	{
		var rounds = new[] { 2, 3, 4, 5 }.Select(n => Round(n, n == 5 ? MapSide.CT : MapSide.T)).ToList();

		var result = Analyze(
			ProReferences.Of(ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, 0.5)), rounds, FullBuyEconomy());

		Assert.DoesNotContain(result.Insights, i => i.Code == "full-buy-t");
		Assert.Equal(ProVerdict.NoClearDifference, Assert.Single(result.Comparisons, c => c.Code == "full-buy-t").Verdict);
	}

	[Fact]
	public void Should_call_an_unusual_habit_different_not_worse()
	{
		var rounds = new[] { 2, 3, 4, 5, 6, 7 }.Select(n => Round(n, MapSide.T, plantSite: DemoBombSite.A)).ToList();
		var pro = ProReferences.Of(ProReferences.Row(TeamMeasures.PlantTime, MapSide.T, 70, low: 60, high: 80));

		var insight = Assert.Single(Analyze(pro, rounds).Insights, i => i.Code == "plant-time-t");

		Assert.Equal(InsightTone.Neutral, insight.Tone);
		Assert.EndsWith("Inaczej, niekoniecznie gorzej.", insight.Detail);
		Assert.Equal([2, 3, 4, 5, 6, 7], insight.Rounds);
	}

	[Fact]
	public void Should_summarise_pistol_rounds_with_their_follow_ups()
	{
		var rounds = new List<DemoTimelineRound>
		{
			Round(1, MapSide.T), Round(2, MapSide.T), Round(3, MapSide.T), Round(13, MapSide.T, teamAOnT: false)
		};

		var pistols = Assert.Single(Analyze(ProReference.Empty, rounds).Insights, i => i.Code == "pistol");

		Assert.Equal("Pistolówki: 1 z 2", pistols.Title);
		Assert.Contains("R1 (T): wygrana, kolejne rundy też wzięliśmy", pistols.Detail);
		Assert.Equal(InsightTone.Neutral, pistols.Tone);
		Assert.Equal([1, 13], pistols.Rounds);
	}

	[Fact]
	public void Should_name_the_zone_where_most_opening_duels_are_lost()
	{
		// Team A on CT loses three openings in Mirage B site: the victim (ours) stood on B.
		var bSite = new DemoPosition(0, 0, 0, 225f / 1374, 242f / 1196);
		var rounds = new[] { 13, 14, 15 }.Select(n => Round(n, MapSide.T, teamAOnT: false)).ToList();
		var kills = rounds.Select(r => Kill(r.Number, 3, 1, isOpening: true, teamAOnT: false, victimPosition: bSite)).ToList();

		var insight = Assert.Single(Analyze(ProReference.Empty, rounds, kills: kills).Insights, i => i.Code == "opening-zone");

		Assert.Equal(InsightTone.Neutral, insight.Tone);
		Assert.Equal("Najwięcej pierwszych pojedynków tracicie w: CT B", insight.Title);
		Assert.Equal([13, 14, 15], insight.Rounds);
	}

	[Fact]
	public void Should_keep_the_cap_and_put_problems_first()
	{
		// T rounds are all lost and CT rounds all won, with plants and opening duels to match.
		var lost = new[] { 2, 3, 4, 5 };
		var won = new[] { 14, 15, 16, 17 };
		var rounds = lost.Select(n => Round(n, MapSide.CT, plantSite: DemoBombSite.A))
			.Concat(won.Select(n => Round(n, MapSide.CT, teamAOnT: false, plantSite: DemoBombSite.A)))
			.ToList();
		var economy = lost.Select(n => Economy(n, 5000, 5000))
			.Concat(won.Select(n => Economy(n, 5000, 5000, teamAOnT: false)))
			.ToList();
		var kills = lost.Select(n => Kill(n, 3, 1, isOpening: true))
			.Concat(won.Select(n => Kill(n, 1, 3, isOpening: true, teamAOnT: false)))
			.ToList();
		var match = Match(rounds, economy, kills);

		var all = MatchInsightRules.BuildAll(match, ProReferences.Rated(0.5));
		var capped = MatchInsightRules.Build(match, ProReferences.Rated(0.5));

		Assert.True(all.Count > MatchInsightRules.MaxInsights);
		Assert.Equal(MatchInsightRules.MaxInsights, capped.Count);
		Assert.Equal(all.Take(MatchInsightRules.MaxInsights).Select(i => i.Code), capped.Select(i => i.Code));
		var tones = all.Select(i => i.Tone == InsightTone.Negative ? 0 : i.Tone == InsightTone.Positive ? 1 : 2).ToList();
		Assert.Equal(tones.OrderBy(t => t), tones);
	}

	#endregion

	#region Private Methods

	private static List<DemoTimelineRound> FullBuys(bool won) =>
		new[] { 2, 3, 4, 5 }.Select(n => Round(n, won ? MapSide.T : MapSide.CT)).ToList();

	private static List<DemoRoundEconomy> FullBuyEconomy() =>
		new[] { 2, 3, 4, 5 }.Select(n => Economy(n, 5000, 5000)).ToList();

	private static LoadedMatchTimeline Match(
		IReadOnlyList<DemoTimelineRound> rounds,
		IReadOnlyList<DemoRoundEconomy>? economy = null,
		IReadOnlyList<DemoKill>? kills = null) =>
		new(Stored(Timeline(rounds, economy, kills)), DemoTimelineFactory.TeamA);

	private static MatchRuleResult Analyze(
		ProReference pro,
		IReadOnlyList<DemoTimelineRound> rounds,
		IReadOnlyList<DemoRoundEconomy>? economy = null,
		IReadOnlyList<DemoKill>? kills = null) =>
		MatchInsightRules.Analyze(Match(rounds, economy, kills), pro);

	#endregion
}
