#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks.Team;

/// <summary>The limits of "better" and "worse" in one match, against a pro sample of 180 cases.</summary>
public class ProVerdictTests
{
	#region Public Methods

	[Theory]
	[InlineData(0, 6, 90, ProVerdict.Worse)]
	[InlineData(1, 6, 90, ProVerdict.NoClearDifference)]
	[InlineData(5, 6, 90, ProVerdict.NoClearDifference)]
	[InlineData(6, 6, 90, ProVerdict.Better)]
	[InlineData(2, 6, 126, ProVerdict.Worse)]
	[InlineData(3, 6, 126, ProVerdict.NoClearDifference)]
	[InlineData(6, 6, 126, ProVerdict.NoClearDifference)]
	[InlineData(1, 8, 90, ProVerdict.Worse)]
	[InlineData(2, 8, 90, ProVerdict.NoClearDifference)]
	[InlineData(7, 8, 90, ProVerdict.Better)]
	[InlineData(2, 11, 90, ProVerdict.Worse)]
	[InlineData(3, 11, 90, ProVerdict.NoClearDifference)]
	[InlineData(9, 11, 90, ProVerdict.Better)]
	[InlineData(4, 35, 45, ProVerdict.Worse)]
	[InlineData(5, 35, 45, ProVerdict.NoClearDifference)]
	[InlineData(13, 35, 45, ProVerdict.NoClearDifference)]
	[InlineData(14, 35, 45, ProVerdict.Better)]
	public void Should_judge_a_match(int x, int n, int proX, ProVerdict expected)
	{
		var verdict = ProVerdictRules.Judge(x, n, proX, 180, TeamMeasureDirection.MoreIsBetter, ComparisonScope.Match);

		Assert.Equal(expected, verdict);
	}

	[Fact]
	public void Should_turn_the_verdict_around_when_less_is_better()
	{
		var verdict = ProVerdictRules.Judge(6, 6, 90, 180, TeamMeasureDirection.LessIsBetter, ComparisonScope.Match);

		Assert.Equal(ProVerdict.Worse, verdict);
	}

	[Fact]
	public void Should_never_call_a_neutral_measure_better_or_worse()
	{
		var verdict = ProVerdictRules.Judge(0, 100, 180, 180, TeamMeasureDirection.Neutral, ComparisonScope.Map);

		Assert.Equal(ProVerdict.NoClearDifference, verdict);
	}

	#endregion
}
