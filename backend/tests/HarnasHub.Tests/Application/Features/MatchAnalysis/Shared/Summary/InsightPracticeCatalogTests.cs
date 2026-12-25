#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>Which insight codes lead to an exercise.</summary>
public class InsightPracticeCatalogTests
{
	#region Public Methods

	[Theory]
	[InlineData("buy-full")]
	[InlineData("buy-force")]
	[InlineData("pistols")]
	[InlineData("opening-zone")]
	[InlineData("opening-t")]
	[InlineData("opening-ct")]
	[InlineData("post-plant")]
	[InlineData("retakes")]
	[InlineData("anti-eco")]
	public void Should_have_an_exercise_for_every_problem_worth_training(string code) =>
		Assert.NotNull(InsightPracticeCatalog.Find(code));

	[Theory]
	[InlineData("buy-eco")]
	[InlineData("buy-semieco")]
	[InlineData("team-unknown")]
	public void Should_have_no_exercise_for_expected_losses_and_notices(string code) =>
		Assert.Null(InsightPracticeCatalog.Find(code));

	#endregion
}
