using HarnasHub.Application.Features.SteamLink.CompleteSteamLink;
using Xunit;

namespace HarnasHub.Tests.Application.Features.SteamLink;

public class CompleteSteamLinkCommandValidatorTests
{
	#region Public Methods

	[Theory]
	[InlineData(200, 30, 2048, true)]
	[InlineData(201, 1, 1, false)]
	[InlineData(0, 1, 1, false)]
	[InlineData(1, 31, 1, false)]
	[InlineData(1, 0, 1, false)]
	[InlineData(1, 1, 2049, false)]
	public void Should_enforce_the_size_limits(int stateLength, int fields, int valueLength, bool valid)
	{
		var parameters = Enumerable.Range(0, fields).ToDictionary(i => $"openid.f{i}", _ => new string('v', valueLength));

		var result = new CompleteSteamLinkCommandValidator().Validate(new CompleteSteamLinkCommand(new string('s', stateLength), parameters));

		Assert.Equal(valid, result.IsValid);
	}

	[Theory]
	[InlineData("openid.claimed.id")]
	[InlineData("openid.Mode")]
	[InlineData("mode")]
	public void Should_refuse_a_field_name_steam_could_read_differently(string key)
	{
		var command = new CompleteSteamLinkCommand("s", new Dictionary<string, string> { [key] = "1" });

		Assert.False(new CompleteSteamLinkCommandValidator().Validate(command).IsValid);
	}

	#endregion
}
