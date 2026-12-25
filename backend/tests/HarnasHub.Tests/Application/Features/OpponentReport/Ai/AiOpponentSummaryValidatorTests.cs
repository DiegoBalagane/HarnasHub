#region Usings

using HarnasHub.Application.Features.OpponentReport.Ai;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Ai;

public class AiOpponentSummaryValidatorTests
{
	#region Private Fields

	private static readonly AiOpponentInput Input = new(
		[new("Mirage:T:Target:A", 18, 30, "High"), new("Mirage:CT:EarlyKill", 2, 8, "Low")]);

	#endregion

	#region Public Methods

	[Fact]
	public void Should_attach_our_numbers_and_the_weakest_confidence()
	{
		var points = AiOpponentSummaryValidator.Validate(Input, [new(" Idą na A. ", ["Mirage:T:Target:A", "Mirage:CT:EarlyKill"])]);

		var point = Assert.Single(points);
		Assert.Equal("Idą na A.", point.Text);
		Assert.Equal("Low", point.Confidence);
		Assert.Equal([(18, 30), (2, 8)], point.Evidence.Select(e => (e.Count, e.Sample)));
	}

	[Fact]
	public void Should_drop_points_without_a_known_metric_or_too_long()
	{
		var points = AiOpponentSummaryValidator.Validate(Input,
		[
			new("bez metryki", []),
			new("zmyślona", ["Mirage:T:Target:C"]),
			new("jedna zmyślona", ["Mirage:T:Target:A", "x"]),
			new(new string('a', AiOpponentSummaryValidator.MaxTextLength + 1), ["Mirage:T:Target:A"]),
			new(" ", ["Mirage:T:Target:A"])
		]);

		Assert.Empty(points);
	}

	[Fact]
	public void Should_keep_at_most_five_points()
	{
		var drafts = Enumerable.Range(0, 8).Select(i => new AiOpponentPointDraft($"punkt {i}", ["Mirage:T:Target:A"])).ToList();

		Assert.Equal(AiOpponentSummaryValidator.MaxPoints, AiOpponentSummaryValidator.Validate(Input, drafts).Count);
	}

	#endregion
}
