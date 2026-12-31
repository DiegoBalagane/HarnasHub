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
	[InlineData("full-buy-t")]
	[InlineData("full-buy-ct")]
	[InlineData("openings-t")]
	[InlineData("openings-ct")]
	[InlineData("advantage-t")]
	[InlineData("comeback-ct")]
	[InlineData("after-plant-t")]
	[InlineData("retake-ct")]
	[InlineData("traded-t")]
	[InlineData("alone-ct")]
	[InlineData("unused-nades-t")]
	public void Should_have_an_exercise_for_every_problem_worth_training(string code) =>
		Assert.NotNull(InsightPracticeCatalog.Find(code));

	[Theory]
	[InlineData("pistol")]
	[InlineData("eco")]
	[InlineData("force")]
	[InlineData("clutch")]
	[InlineData("opening-zone")]
	[InlineData("entry-player")]
	[InlineData("entry-smokes-t")]
	[InlineData("team-unknown")]
	[InlineData("buy-full")]
	public void Should_have_no_exercise_for_plain_facts_and_old_codes(string code) =>
		Assert.Null(InsightPracticeCatalog.Find(code));

	#endregion
}
