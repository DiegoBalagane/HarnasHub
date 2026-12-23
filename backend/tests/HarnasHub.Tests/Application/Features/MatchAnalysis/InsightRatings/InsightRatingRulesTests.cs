#region Usings

using HarnasHub.Application.Features.MatchAnalysis.AddMissedInsight;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.RateInsight;
using HarnasHub.Core.Enums;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.InsightRatings;

public class InsightRatingRulesTests
{
	#region Public Methods

	[Theory]
	[InlineData("pistols", InsightVerdict.Accurate, 1, true)]
	[InlineData("pistols", InsightVerdict.Irrelevant, null, true)]
	[InlineData("", InsightVerdict.Accurate, null, false)]
	[InlineData("pistols", (InsightVerdict)9, null, false)]
	[InlineData("pistols", InsightVerdict.Accurate, 4, false)]
	public void Rate_validator(string code, InsightVerdict verdict, int? importance, bool valid)
	{
		var command = new RateInsightCommand(Guid.NewGuid(), code, verdict, importance, null);

		Assert.Equal(valid, new RateInsightCommandValidator().Validate(command).IsValid);
	}

	[Theory]
	[InlineData("ok", 3, true)]
	[InlineData("   ", null, false)]
	[InlineData("ok", 0, false)]
	public void Missed_finding_validator(string text, int? importance, bool valid)
	{
		var command = new AddMissedInsightCommand(Guid.NewGuid(), text, importance);

		Assert.Equal(valid, new AddMissedInsightCommandValidator().Validate(command).IsValid);
	}

	[Fact]
	public void Validators_limit_text_length()
	{
		var text = new string('a', 1001);

		Assert.False(new AddMissedInsightCommandValidator().Validate(new AddMissedInsightCommand(Guid.NewGuid(), text, null)).IsValid);
		Assert.False(new RateInsightCommandValidator()
			.Validate(new RateInsightCommand(Guid.NewGuid(), "pistols", InsightVerdict.Accurate, null, text)).IsValid);
	}

	[Theory]
	[InlineData("Kuba i Kuby oraz Kubie", "[gracz] i [gracz] oraz [gracz]")]
	[InlineData("s1mple'a i S1MPLE", "[gracz] i [gracz]")]
	[InlineData("ZywOo_fan zostaje", "ZywOo_fan zostaje")]
	[InlineData("<@123456789012345678> STEAM_1:0:12345 [U:1:12345]", "[id] [id] [id]")]
	public void Anonymizer_masks_names_and_ids(string text, string expected)
	{
		var anonymizer = new FreeTextAnonymizer(["Kuba", "s1mple", "ZywOo"], []);

		Assert.Equal(expected, anonymizer.Scrub(text));
	}

	#endregion
}
