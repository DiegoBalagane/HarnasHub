#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;

/// <summary>Problems name the player and the cause only where the timeline shows one. Team A (1, 2) is "us", plays T and
/// loses every round.</summary>
public class MatchInsightCauseTests
{
	#region Public Methods

	[Fact]
	public void Should_name_who_keeps_dying_first_in_lost_full_buys()
	{
		var insights = Build([2, 3, 4, 5], number => [Kill(number, 3, 1, 10f, isOpening: true)], fullBuy: true);

		var buy = Assert.Single(insights, i => i.Code == "full-buy-t");
		Assert.Contains("W 4 z 4 przegranych rywal zdobył pierwsze zabójstwo", buy.Detail);
		Assert.Contains("Najczęściej ginął wtedy jako pierwszy: p1 (4: R2, R3, R4, R5)", buy.Detail);
		var opening = Assert.Single(insights, i => i.Code == "openings-t");
		Assert.Contains("p1 (4: R2, R3, R4, R5)", opening.Detail);
		Assert.Contains("Bez pomsty: 4 z 4", opening.Detail);
	}

	[Fact]
	public void Should_not_name_a_player_when_two_die_first_equally_often()
	{
		var insights = Build([2, 3, 4, 5], number => [Kill(number, 3, number % 2 == 0 ? 1 : 2, 10f, isOpening: true)], fullBuy: true);

		var buy = Assert.Single(insights, i => i.Code == "full-buy-t");
		Assert.Contains("W 4 z 4 przegranych", buy.Detail);
		Assert.DoesNotContain("Najczęściej ginął", buy.Detail);
	}

	[Fact]
	public void Should_give_no_cause_without_kills()
	{
		var insights = Build([2, 3, 4, 5], _ => [], fullBuy: true);

		var buy = Assert.Single(insights, i => i.Code == "full-buy-t");
		Assert.DoesNotContain("pierwsze zabójstwo", buy.Detail);
	}

	[Fact]
	public void Should_say_how_many_players_were_alive_when_a_lost_plant_went_down()
	{
		// R2: a kill before the plant leaves us two against one. R3-R5: nobody has died yet.
		var insights = Build([2, 3, 4, 5], number => number == 2 ? [Kill(number, 1, 3, 10f)] : [], fullBuy: true, plant: true);

		var postPlant = Assert.Single(insights, i => i.Code == "after-plant-t");
		Assert.Contains("mieliście przewagę liczebną w 1 (R2)", postPlant.Detail);
		Assert.Contains("równe siły w 3 (R3, R4, R5)", postPlant.Detail);
	}

	[Fact]
	public void Should_not_count_players_without_economy_data()
	{
		var insights = Build([2, 3, 4, 5], _ => [], fullBuy: false, plant: true);

		Assert.DoesNotContain("W chwili plantu", Assert.Single(insights, i => i.Code == "after-plant-t").Detail);
	}

	#endregion

	#region Private Methods

	private static DemoKill Kill(int round, long killer, long victim, float seconds, bool isOpening = false) =>
		MatchTimelineFactory.Kill(round, killer, victim, isOpening, seconds: seconds);

	private static IReadOnlyList<MatchInsightDto> Build(IReadOnlyList<int> numbers, Func<int, DemoKill[]> kills, bool fullBuy, bool plant = false)
	{
		var timeline = MatchTimelineFactory.Timeline(
			numbers.Select(n => MatchTimelineFactory.Round(n, MapSide.CT, plantSite: plant ? DemoBombSite.A : null)).ToList(),
			fullBuy ? numbers.Select(n => MatchTimelineFactory.Economy(n, 5000, 5000)).ToList() : null,
			numbers.SelectMany(kills).ToList());
		return MatchInsightRules.BuildAll(
			new LoadedMatchTimeline(MatchTimelineFactory.Stored(timeline), DemoTimelineFactory.TeamA), ProReferences.Rated(0.5));
	}

	#endregion
}
