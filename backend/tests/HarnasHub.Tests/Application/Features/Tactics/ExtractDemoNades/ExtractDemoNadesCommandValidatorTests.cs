#region Usings

using HarnasHub.Application.Features.Tactics.ExtractDemoNades;

#endregion

namespace HarnasHub.Tests.Application.Features.Tactics.ExtractDemoNades;

/// <summary>Covers the validation rules of <see cref="ExtractDemoNadesCommand"/>.</summary>
public class ExtractDemoNadesCommandValidatorTests
{
	#region Public Methods

	[Fact]
	public void Should_accept_an_object_key()
	{
		Assert.True(new ExtractDemoNadesCommandValidator().Validate(new ExtractDemoNadesCommand("demos/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")).IsValid);
	}

	[Theory]
	[InlineData("matches/11111111-1111-1111-1111-111111111111/timeline.json.gz")]
	[InlineData("analysis-boards/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
	[InlineData("demos/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
	[InlineData("demos/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/x")]
	public void Should_reject_any_other_object(string key)
	{
		Assert.False(new ExtractDemoNadesCommandValidator().Validate(new ExtractDemoNadesCommand(key)).IsValid);
	}

	[Fact]
	public void Should_reject_an_empty_object_key()
	{
		Assert.False(new ExtractDemoNadesCommandValidator().Validate(new ExtractDemoNadesCommand("")).IsValid);
	}

	#endregion
}
