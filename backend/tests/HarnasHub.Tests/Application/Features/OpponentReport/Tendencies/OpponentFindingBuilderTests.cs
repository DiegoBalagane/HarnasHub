#region Usings

using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Tendencies;

public class OpponentFindingBuilderTests
{
	#region Public Methods

	[Fact]
	public void Should_give_every_finding_a_sample_at_least_as_large_as_its_count()
	{
		var findings = Build(Demo(16), Demo(16));

		Assert.NotEmpty(findings);
		Assert.All(findings, f =>
		{
			Assert.True(f.Sample > 0, f.Key);
			Assert.InRange(f.Count, 0, f.Sample);
			Assert.False(string.IsNullOrWhiteSpace(f.Unit));
		});
		Assert.Equal(findings.Count, findings.Select(f => f.Key).Distinct().Count());
	}

	[Fact]
	public void Should_say_nothing_below_the_threshold()
	{
		Assert.Empty(Build(Demo(AntiStratRules.MinRounds - 1)));
	}

	[Fact]
	public void Should_mention_the_buy_after_a_lost_pistol_only_once()
	{
		var findings = Build(Demo(16), Demo(16));

		Assert.Single(findings, f => f.Text.StartsWith("Po przegranym pistolu"));
		Assert.Equal("Economy:AfterLostPistol", findings.Single(f => f.Text.StartsWith("Po przegranym pistolu")).Key);
	}

	#endregion

	#region Private Methods

	/// <summary>A demo of <paramref name="rounds"/> T rounds going to B, with a lost pistol round followed by a force buy.</summary>
	private static OpponentDemoFacts Demo(int rounds) => Facts(Enumerable.Range(1, rounds).Select(n =>
		TRound(n, MapArea.B, 90f, won: n != 1, buy: n == 1 ? "Pistol" : n == 2 ? "Force" : "Full")));

	private static List<OpponentFindingDto> Build(params OpponentDemoFacts[] demos) => OpponentFindingBuilder.Build(
		[OpponentTendencyAggregator.Aggregate(MapName.Mirage, demos)], EconomyTendencyAggregator.Aggregate(demos));

	#endregion
}
