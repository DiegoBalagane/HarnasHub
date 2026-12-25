#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;

/// <summary>Which rounds back each rule insight, and the uncapped list the summary ranks.</summary>
public class MatchInsightRulesEvidenceTests
{
	#region Public Methods

	[Theory]
	[InlineData(0, InsightTone.Negative)]
	[InlineData(3, InsightTone.Positive)]
	[InlineData(2, InsightTone.Neutral)]
	public void Should_back_bomb_rules_with_the_rounds_matching_their_tone(int plantsWon, InsightTone tone)
	{
		// Three of our plants in rounds 2-4 (post-plant: 0/3 negative, 3/3 positive, 2/3 neutral).
		var rounds = new[] { 2, 3, 4 }
			.Select(n => MatchTimelineFactory.Round(n, n - 1 <= plantsWon ? MapSide.T : MapSide.CT, plantSite: DemoBombSite.A))
			.ToList();

		var insight = Assert.Single(Build(rounds), i => i.Code == "post-plant");

		Assert.Equal(tone, insight.Tone);
		Assert.Equal([2, 3, 4], insight.Rounds);
	}

	[Fact]
	public void Should_back_problems_with_lost_rounds_and_strengths_with_won_ones()
	{
		// Post-plant won once in three (a problem), anti-eco lost in R5 only, both pistols won.
		var rounds = new List<DemoTimelineRound>
		{
			MatchTimelineFactory.Round(1, MapSide.T),
			MatchTimelineFactory.Round(2, MapSide.T, plantSite: DemoBombSite.A),
			MatchTimelineFactory.Round(3, MapSide.CT, plantSite: DemoBombSite.A),
			MatchTimelineFactory.Round(4, MapSide.CT, plantSite: DemoBombSite.A),
			MatchTimelineFactory.Round(5, MapSide.CT),
			MatchTimelineFactory.Round(6, MapSide.T),
			MatchTimelineFactory.Round(13, MapSide.CT, teamAOnT: false)
		};
		var economy = new[] { MatchTimelineFactory.Economy(5, 4500, 600), MatchTimelineFactory.Economy(6, 4500, 600) };

		var insights = Build(rounds, economy);

		Assert.Equal([3, 4], Assert.Single(insights, i => i.Code == "post-plant").Rounds);
		Assert.Equal([5], Assert.Single(insights, i => i.Code == "anti-eco").Rounds);
		Assert.Equal([1, 13], Assert.Single(insights, i => i.Code == "pistols").Rounds);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Should_back_opening_rules_with_the_openings_won_or_lost(bool weLose)
	{
		var bSite = new DemoPosition(0, 0, 0, 225f / 1374, 242f / 1196);
		var rounds = new[] { 14, 15, 16, 17 }.Select(n => MatchTimelineFactory.Round(n, MapSide.T, teamAOnT: false)).ToList();
		// The last opening goes the other way, so it is not evidence.
		var kills = rounds.Select(r => (r.Number == 17) != weLose
				? MatchTimelineFactory.Kill(r.Number, 3, 1, isOpening: true, teamAOnT: false, victimPosition: bSite)
				: MatchTimelineFactory.Kill(r.Number, 1, 3, isOpening: true, teamAOnT: false))
			.ToList();

		var insights = Build(rounds, kills: kills);

		Assert.Equal([14, 15, 16], Assert.Single(insights, i => i.Code == "opening-ct").Rounds);
		if (weLose)
		{
			Assert.Equal([14, 15, 16], Assert.Single(insights, i => i.Code == "opening-zone").Rounds);
		}
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Should_back_retakes_and_buys_with_the_rounds_matching_their_tone(bool won)
	{
		var rounds = new[] { 14, 15, 16 }
			.Select(n => MatchTimelineFactory.Round(n, won ? MapSide.CT : MapSide.T, teamAOnT: false, plantSite: DemoBombSite.A))
			.ToList();
		var economy = new[] { 14, 15, 16 }.Select(n => MatchTimelineFactory.Economy(n, 3000, 4500, teamAOnT: false)).ToList();

		var insights = Build(rounds, economy);

		Assert.Equal([14, 15, 16], Assert.Single(insights, i => i.Code == "retakes").Rounds);
		Assert.Equal([14, 15, 16], Assert.Single(insights, i => i.Code == "buy-force").Rounds);
	}

	[Fact]
	public void Build_all_should_go_past_the_cap_that_build_keeps()
	{
		var rounds = new List<DemoTimelineRound> { MatchTimelineFactory.Round(1, MapSide.CT) };
		var economy = new List<DemoRoundEconomy>();
		foreach (var (numbers, value) in new[] { (new[] { 2, 3, 4 }, 600), (new[] { 5, 6, 7 }, 2000), (new[] { 8, 9, 10, 11 }, 3000), (new[] { 14, 15, 16, 17 }, 4500) })
		{
			foreach (var n in numbers)
			{
				rounds.Add(MatchTimelineFactory.Round(n, MapSide.CT, plantSite: DemoBombSite.A));
				economy.Add(MatchTimelineFactory.Economy(n, value, 600));
			}
		}

		var dto = MatchTimelineMapper.Map(
			MatchTimelineFactory.Stored(MatchTimelineFactory.Timeline(rounds, economy)), DemoTimelineFactory.TeamA);
		var all = MatchInsightRules.BuildAll(dto);
		var capped = MatchInsightRules.Build(dto);

		Assert.True(all.Count > MatchInsightRules.MaxInsights);
		Assert.Equal(MatchInsightRules.MaxInsights, capped.Count);
		Assert.Equal(all.Take(MatchInsightRules.MaxInsights).Select(i => i.Code), capped.Select(i => i.Code));
	}

	[Theory]
	[InlineData(0, InsightTone.Negative, new[] { 1, 13 })]
	[InlineData(1, InsightTone.Neutral, new[] { 1, 13 })]
	[InlineData(2, InsightTone.Positive, new[] { 1, 13 })]
	public void Should_back_pistols_with_the_rounds_matching_their_tone(int won, InsightTone tone, int[] expected)
	{
		var rounds = new[]
		{
			MatchTimelineFactory.Round(1, won >= 1 ? MapSide.T : MapSide.CT),
			MatchTimelineFactory.Round(13, won >= 2 ? MapSide.CT : MapSide.T, teamAOnT: false)
		};

		var pistols = Assert.Single(Build(rounds), i => i.Code == "pistols");

		Assert.Equal(tone, pistols.Tone);
		Assert.Equal(expected, pistols.Rounds);
	}

	[Fact]
	public void Should_back_a_neutral_buy_with_the_whole_sample()
	{
		// One force buy of three won: neither a strength nor, with a round won, a problem.
		var rounds = new[] { 2, 3, 4 }.Select(n => MatchTimelineFactory.Round(n, n == 2 ? MapSide.T : MapSide.CT)).ToList();
		var economy = new[] { 2, 3, 4 }.Select(n => MatchTimelineFactory.Economy(n, 3000, 4500)).ToList();

		var force = Assert.Single(Build(rounds, economy), i => i.Code == "buy-force");

		Assert.Equal(InsightTone.Neutral, force.Tone);
		Assert.Equal([2, 3, 4], force.Rounds);
	}

	[Fact]
	public void Should_back_weak_full_buys_with_the_lost_rounds()
	{
		var rounds = new[] { 2, 3, 4, 5 }.Select(n => MatchTimelineFactory.Round(n, n == 3 ? MapSide.T : MapSide.CT)).ToList();
		var economy = new[] { 2, 3, 4, 5 }.Select(n => MatchTimelineFactory.Economy(n, 4500, 4500)).ToList();

		var full = Assert.Single(Build(rounds, economy), i => i.Code == "buy-full");

		Assert.Equal([2, 4, 5], full.Rounds);
	}

	[Fact]
	public void Should_back_a_won_anti_eco_with_every_round_of_it()
	{
		var rounds = new[] { MatchTimelineFactory.Round(5, MapSide.T), MatchTimelineFactory.Round(6, MapSide.T) };
		var economy = new[] { MatchTimelineFactory.Economy(5, 4500, 600), MatchTimelineFactory.Economy(6, 4500, 600) };

		var antiEco = Assert.Single(Build(rounds, economy), i => i.Code == "anti-eco");

		Assert.Equal(InsightTone.Positive, antiEco.Tone);
		Assert.Equal([5, 6], antiEco.Rounds);
	}

	[Fact]
	public void Should_back_neutral_retakes_with_the_whole_sample()
	{
		// One retake of three won sits between the two thresholds.
		var rounds = new[] { 14, 15, 16 }
			.Select(n => MatchTimelineFactory.Round(n, n == 14 ? MapSide.CT : MapSide.T, teamAOnT: false, plantSite: DemoBombSite.A))
			.ToList();

		var retakes = Assert.Single(Build(rounds), i => i.Code == "retakes");

		Assert.Equal(InsightTone.Neutral, retakes.Tone);
		Assert.Equal([14, 15, 16], retakes.Rounds);
	}

	[Theory]
	[InlineData(true, InsightTone.Negative)]
	[InlineData(false, InsightTone.Positive)]
	public void Should_back_openings_on_t_with_the_openings_won_or_lost(bool weLose, InsightTone tone)
	{
		var rounds = new[] { 2, 3, 4, 5 }.Select(n => MatchTimelineFactory.Round(n, MapSide.T)).ToList();
		// The last opening goes the other way, so it is not evidence.
		var kills = rounds.Select(r => (r.Number == 5) != weLose
				? MatchTimelineFactory.Kill(r.Number, 3, 1, isOpening: true)
				: MatchTimelineFactory.Kill(r.Number, 1, 3, isOpening: true))
			.ToList();

		var openings = Assert.Single(Build(rounds, kills: kills), i => i.Code == "opening-t");

		Assert.Equal(tone, openings.Tone);
		Assert.Equal([2, 3, 4], openings.Rounds);
	}

	#endregion

	#region Private Methods

	private static IReadOnlyList<MatchInsightDto> Build(
		IReadOnlyList<DemoTimelineRound> rounds,
		IReadOnlyList<DemoRoundEconomy>? economy = null,
		IReadOnlyList<DemoKill>? kills = null)
	{
		var timeline = MatchTimelineFactory.Timeline(rounds, economy, kills);
		return MatchInsightRules.Build(MatchTimelineMapper.Map(MatchTimelineFactory.Stored(timeline), DemoTimelineFactory.TeamA));
	}

	#endregion
}
