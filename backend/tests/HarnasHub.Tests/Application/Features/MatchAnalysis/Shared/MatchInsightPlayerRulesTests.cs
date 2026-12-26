#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;

public class MatchInsightPlayerRulesTests
{
	#region Public Methods

	[Fact]
	public void Should_report_untraded_deaths_lost_clutches_and_a_losing_entry_player()
	{
		// Player 1 opens every round with a death nobody avenges, leaving player 2 alone against two.
		var insights = Build(Enumerable.Range(2, 10).ToList(), number => [Kill(number, 3, 1, 10f, isOpening: true), Kill(number, 2, 4, 30f)]);

		var trades = Assert.Single(insights, i => i.Code == "trades");
		Assert.Equal(("Pomszczanie: 0/10", InsightTone.Negative), (trades.Title, trades.Tone));
		Assert.Contains("p1 (10)", trades.Detail);
		var clutches = Assert.Single(insights, i => i.Code == "clutches");
		Assert.Equal("Clutche: 0/10", clutches.Title);
		Assert.Contains("p2", clutches.Detail);
		Assert.Equal("Wejścia – p1: 0/10", Assert.Single(insights, i => i.Code == "entry-player").Title);
		Assert.All(new[] { "trades", "clutches", "entry-player" }, code => Assert.NotNull(InsightPracticeCatalog.Find(code)));
	}

	[Fact]
	public void Should_praise_trading_when_deaths_are_avenged()
	{
		var insights = Build(Enumerable.Range(2, 10).ToList(), number => [Kill(number, 3, 1, 10f), Kill(number, 2, 3, 12f)]);

		Assert.Equal(InsightTone.Positive, Assert.Single(insights, i => i.Code == "trades").Tone);
	}

	[Theory]
	[InlineData(4, true)]
	[InlineData(5, false)]
	public void Should_mark_a_small_sample(int sampleSize, bool small)
	{
		var insight = new MatchInsightDto("x", InsightTone.Negative, "t", "d", sampleSize);

		Assert.Equal(small, insight.IsSmallSample);
	}

	#endregion

	#region Private Methods

	private static DemoKill Kill(int round, long killer, long victim, float seconds, bool isOpening = false) =>
		MatchTimelineFactory.Kill(round, killer, victim, isOpening, seconds: seconds);

	// Team A plays T in every round and loses it.
	private static IReadOnlyList<MatchInsightDto> Build(IReadOnlyList<int> numbers, Func<int, DemoKill[]> kills)
	{
		var timeline = MatchTimelineFactory.Timeline(
			numbers.Select(n => MatchTimelineFactory.Round(n, MapSide.CT)).ToList(), null, numbers.SelectMany(kills).ToList());
		return MatchInsightRules.BuildAll(MatchTimelineMapper.Map(MatchTimelineFactory.Stored(timeline), DemoTimelineFactory.TeamA));
	}

	#endregion
}
