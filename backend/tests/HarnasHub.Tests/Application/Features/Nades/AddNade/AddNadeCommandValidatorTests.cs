using FluentValidation.TestHelper;
using HarnasHub.Application.Features.Nades.AddNade;
using HarnasHub.Core.Enums;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Nades.AddNade;

public class AddNadeCommandValidatorTests
{
	#region Private Fields

	private readonly AddNadeCommandValidator _validator = new();

	#endregion

	#region Public Methods

	[Fact]
	public void Should_have_error_when_map_is_outside_the_current_pool()
	{
		var command = new AddNadeCommand((MapName)99, GrenadeType.Smoke, "Mid smoke", null, null);

		var result = _validator.TestValidate(command);

		result.ShouldHaveValidationErrorFor(x => x.MapName);
	}

	[Fact]
	public void Should_have_error_when_youtube_url_is_malformed()
	{
		var command = new AddNadeCommand(MapName.Mirage, GrenadeType.Smoke, "Mid smoke", null, "not-a-url");

		var result = _validator.TestValidate(command);

		result.ShouldHaveValidationErrorFor(x => x.YoutubeUrl);
	}

	[Theory]
	[InlineData(0.1f, 0.2f, 0.3f, 0.4f, true)]
	[InlineData(0.1f, 0.2f, null, null, false)]
	[InlineData(1.1f, 0.2f, 0.3f, 0.4f, false)]
	public void Should_take_all_four_coordinates_or_none(float? landX, float? landY, float? throwX, float? throwY, bool valid)
	{
		var command = new AddNadeCommand(
			MapName.Mirage, GrenadeType.Smoke, "Mid smoke", null, null, null, landX, landY, throwX, throwY);

		Assert.Equal(valid, _validator.TestValidate(command).IsValid);
	}

	[Fact]
	public void Should_not_have_errors_for_a_valid_command()
	{
		var command = new AddNadeCommand(MapName.Mirage, GrenadeType.Smoke, "Mid smoke", "Z T spawn", "https://youtube.com/watch?v=abc");

		var result = _validator.TestValidate(command);

		result.ShouldNotHaveAnyValidationErrors();
	}

	[Fact]
	public void Should_have_error_when_youtube_url_is_longer_than_the_column()
	{
		var command = new AddNadeCommand(MapName.Mirage, GrenadeType.Smoke, "Mid smoke", null, "https://example.com/" + new string('a', 500));

		var result = _validator.TestValidate(command);

		result.ShouldHaveValidationErrorFor(x => x.YoutubeUrl);
	}

	#endregion
}
