#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using Xunit;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.MatchTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;

/// <summary>Which rounds back each comparison: the lost ones behind "worse", the won ones behind "better".</summary>
public class MatchInsightRulesEvidenceTests
{
	#region Public Methods

	[Theory]
	[InlineData(1, InsightTone.Negative, new[] { 3, 4, 5, 6, 7, 8, 9 })]
	[InlineData(7, InsightTone.Positive, new[] { 2, 3, 4, 5, 6, 7, 8 })]
	public void Should_back_the_after_plant_verdict_with_matching_rounds(int plantsWon, InsightTone tone, int[] expected)
	{
		var rounds = Enumerable.Range(2, 8)
			.Select(n => Round(n, n - 1 <= plantsWon ? MapSide.T : MapSide.CT, plantSite: DemoBombSite.A))
			.ToList();

		var insight = Assert.Single(Build(rounds), i => i.Code == "after-plant-t");

		Assert.Equal(tone, insight.Tone);
		Assert.Equal(expected, insight.Rounds);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Should_back_openings_with_the_duels_won_or_lost(bool weLose)
	{
		var bSite = new DemoPosition(0, 0, 0, 225f / 1374, 242f / 1196);
		var rounds = Enumerable.Range(14, 8).Select(n => Round(n, MapSide.T, teamAOnT: false)).ToList();
		// The last opening goes the other way, so it is not evidence.
		var kills = rounds.Select(r => (r.Number == 21) != weLose
				? Kill(r.Number, 3, 1, isOpening: true, teamAOnT: false, victimPosition: bSite)
				: Kill(r.Number, 1, 3, isOpening: true, teamAOnT: false))
			.ToList();

		var insights = Build(rounds, kills: kills);

		var openings = Assert.Single(insights, i => i.Code == "openings-ct");
		Assert.Equal(weLose ? InsightTone.Negative : InsightTone.Positive, openings.Tone);
		Assert.Equal([14, 15, 16, 17, 18, 19, 20], openings.Rounds);
		if (weLose)
		{
			Assert.Equal([14, 15, 16, 17, 18, 19, 20], Assert.Single(insights, i => i.Code == "opening-zone").Rounds);
		}
	}

	[Theory]
	[InlineData(false, InsightTone.Negative)]
	[InlineData(true, InsightTone.Positive)]
	public void Should_back_retakes_with_the_matching_rounds(bool won, InsightTone tone)
	{
		var rounds = new[] { 14, 15, 16, 17 }
			.Select(n => Round(n, won ? MapSide.CT : MapSide.T, teamAOnT: false, plantSite: DemoBombSite.A))
			.ToList();

		var retakes = Assert.Single(Build(rounds), i => i.Code == "retake-ct");

		Assert.Equal(tone, retakes.Tone);
		Assert.Equal([14, 15, 16, 17], retakes.Rounds);
	}

	[Fact]
	public void Should_back_a_plain_fact_with_the_whole_sample()
	{
		var rounds = new[] { 2, 3, 4 }.Select(n => Round(n, n == 2 ? MapSide.T : MapSide.CT)).ToList();
		var economy = new[] { 2, 3, 4 }.Select(n => Economy(n, 3000, 4500)).ToList();

		var force = Assert.Single(Build(rounds, economy), i => i.Code == "force");

		Assert.Equal(InsightTone.Neutral, force.Tone);
		Assert.Equal([2, 3, 4], force.Rounds);
	}

	#endregion

	#region Private Methods

	private static IReadOnlyList<MatchInsightDto> Build(
		IReadOnlyList<DemoTimelineRound> rounds,
		IReadOnlyList<DemoRoundEconomy>? economy = null,
		IReadOnlyList<DemoKill>? kills = null) =>
		MatchInsightRules.BuildAll(
			new LoadedMatchTimeline(Stored(Timeline(rounds, economy, kills)), DemoTimelineFactory.TeamA), ProReferences.Rated(0.5));

	#endregion
}
