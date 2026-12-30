#region Usings

using HarnasHub.Application.Features.Nades.UpdateNade;
using HarnasHub.Core.Enums;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.UpdateNade;

/// <summary>Field rules of the nade edit.</summary>
public class UpdateNadeCommandValidatorTests
{
	#region Private Fields

	private readonly UpdateNadeCommandValidator _validator = new();

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(MapSide.CT)]
	[InlineData(null)]
	public void Should_accept_an_entry_with_or_without_a_side(MapSide? side)
	{
		Assert.True(_validator.Validate(Command() with { Side = side }).IsValid);
	}

	[Fact]
	public void Should_reject_an_unknown_type_and_side()
	{
		var result = _validator.Validate(Command() with { Type = (GrenadeType)99, Side = (MapSide)99 });

		Assert.Equal(["Type", "Side"], result.Errors.Select(e => e.PropertyName));
	}

	[Theory]
	[InlineData("")]
	[InlineData(null)]
	public void Should_accept_an_empty_title(string? title)
	{
		Assert.True(_validator.Validate(Command() with { Title = title! }).IsValid);
	}

	[Fact]
	public void Should_reject_too_long_title_and_non_web_links()
	{
		var result = _validator.Validate(Command() with { Title = new string('x', 101), YoutubeUrl = "javascript:alert(1)" });

		Assert.Equal(["Title", "YoutubeUrl"], result.Errors.Select(e => e.PropertyName));
	}

	#endregion

	#region Private Methods

	private static UpdateNadeCommand Command() =>
		new(Guid.NewGuid(), GrenadeType.Smoke, "Mid smoke", MapSide.T, null, "https://youtu.be/abc");

	#endregion
}
