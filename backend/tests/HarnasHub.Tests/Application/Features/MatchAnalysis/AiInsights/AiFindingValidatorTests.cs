#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.AiInsights;

public class AiFindingValidatorTests
{
	#region Private Fields

	private static readonly AiMatchInput Input = new("Mirage",
	[
		new AiPlayerInput("P1",
			[new AiMetricInput("Kast:T", 3, 4, 100), new AiMetricInput("Clutches:T:1v1", 30, 40, 20)],
			[new AiRoundFact(4, "T", true, "Full", 1, 0, false, false, false, null, null, false, false)])
	]);

	#endregion

	#region Public Methods

	[Theory]
	[InlineData("P9", "keep", "Tekst.", "Kast:T", 4, "high")]
	[InlineData("P1", "praise", "Tekst.", "Kast:T", 4, "high")]
	[InlineData("P1", "keep", " ", "Kast:T", 4, "high")]
	[InlineData("P1", "keep", "Graj bliżej P2.", "Kast:T", 4, "high")]
	[InlineData("P1", "keep", "Tekst.", "Kast:CT", 4, "high")]
	[InlineData("P1", "keep", "Tekst.", "Kast:T", 9, "high")]
	[InlineData("P1", "keep", "Tekst.", "Kast:T", 4, "certain")]
	[InlineData("P1", "keep", "Tekst.", null, 4, "high")]
	[InlineData("P1", "keep", "Tekst.", "Kast:T", null, "high")]
	public void Should_reject_a_finding_without_evidence_from_the_input(
		string player, string type, string text, string? metric, int? round, string confidence)
	{
		var draft = new AiFindingDraft(player, type, text, metric is null ? [] : [metric], round is null ? [] : [round.Value], confidence);

		var result = AiFindingValidator.Validate(Input, [draft]);

		Assert.Empty(result.Accepted);
		Assert.Equal(1, result.Rejected);
	}

	[Theory]
	[InlineData("Kast:T", "low")]
	[InlineData("Clutches:T:1v1", "high")]
	public void Should_lower_confidence_when_every_cited_metric_is_below_its_minimum(string metric, string expected)
	{
		var result = AiFindingValidator.Validate(Input, [new AiFindingDraft("P1", "keep", "Tekst.", [metric], [4], "high")]);

		Assert.Equal(expected, Assert.Single(result.Accepted).Confidence);
	}

	[Fact]
	public void Should_keep_at_most_three_findings_per_type()
	{
		var draft = new AiFindingDraft("P1", "keep", "Tekst.", ["Kast:T"], [4], "high");

		var result = AiFindingValidator.Validate(Input, [draft, draft, draft, draft, draft with { Type = "improve" }]);

		Assert.Equal(4, result.Accepted.Count);
		Assert.Equal(1, result.Rejected);
	}

	#endregion
}
