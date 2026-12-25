using HarnasHub.Application.Features.Results.AddResult;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Core.Enums;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Results.AddResult;

public class AddResultSteamIdValidatorTests
{
	#region Public Methods

	[Theory]
	[InlineData("76561198012345678", true)]
	[InlineData("0", true)]
	[InlineData("abc", false)]
	[InlineData("123", false)]
	[InlineData("765611980123456789999", false)]
	[InlineData(null, false)]
	public void Demo_player_ids_must_be_parsable(string? steamId, bool valid)
	{
		var player = new AnalyzedDemoPlayerDto(steamId!, "p", 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, []);
		var command = new AddResultCommand("Rywal", 13, 7, null, null, null, DateTime.UtcNow, MatchCategory.Scrimmage, null, null, 20, [player], null);

		var result = new AddResultCommandValidator().Validate(command);

		Assert.Equal(valid, result.IsValid);
	}

	#endregion
}
