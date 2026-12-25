#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>The rating weight and the ranking score.</summary>
public class InsightWeightRulesTests
{
	#region Public Methods

	[Theory]
	[InlineData(0, 0, 0, 1.000)]
	[InlineData(1, 0, 0, 1.091)]
	[InlineData(0, 1, 0, 0.909)]
	[InlineData(0, 0, 1, 0.909)]
	[InlineData(8, 2, 0, 1.300)]
	[InlineData(2, 6, 0, 0.778)]
	[InlineData(20, 0, 0, 1.667)]
	[InlineData(0, 10, 10, 0.333)]
	public void Should_weigh_a_type_by_its_verdicts(int accurate, int inaccurate, int irrelevant, double expected)
	{
		var weight = InsightWeightRules.Weight(new InsightRatingTally(accurate, inaccurate, irrelevant));

		Assert.Equal(expected, weight, 3);
	}

	[Theory]
	[InlineData(3, 7)]
	[InlineData(0, 1000)]
	public void Should_be_symmetric_and_stay_between_zero_and_two(int good, int bad)
	{
		var up = InsightWeightRules.Weight(new InsightRatingTally(bad, good, 0));
		var down = InsightWeightRules.Weight(new InsightRatingTally(good, bad, 0));

		Assert.Equal(2, up + down, 10);
		Assert.InRange(down, double.Epsilon, 2);
		Assert.InRange(up, double.Epsilon, 2);
	}

	[Fact]
	public void Should_score_the_share_of_supporting_rounds_times_the_weight()
	{
		Assert.Equal(0.625, InsightWeightRules.Score(5, InsightRatingTally.None));
		Assert.Equal(0.486111, InsightWeightRules.Score(5, new InsightRatingTally(2, 6, 0)));
		Assert.Equal(0.623377, InsightWeightRules.Score(4, new InsightRatingTally(1, 0, 0)));
	}

	#endregion
}
