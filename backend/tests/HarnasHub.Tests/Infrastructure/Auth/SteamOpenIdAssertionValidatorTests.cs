using HarnasHub.Infrastructure.Auth;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Auth;

public class SteamOpenIdAssertionValidatorTests
{
	#region Private Fields

	private const string ReturnTo = "https://hub.example/api/steam/link/callback?state=abc";
	private const string SteamId = "76561198012345678";
	private static readonly DateTimeOffset Now = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

	#endregion

	#region Public Methods

	[Fact]
	public void Should_return_the_steam_id_of_a_valid_assertion() =>
		Assert.Equal(SteamId, SteamOpenIdAssertionValidator.Validate(Valid(), ReturnTo, Now));

	[Theory]
	[InlineData("mode", "cancel")]
	[InlineData("ns", "http://specs.openid.net/auth/1.1")]
	[InlineData("op_endpoint", "http://steamcommunity.com/openid/login")]
	[InlineData("op_endpoint", "https://steamcommunity.com.evil.example/openid/login")]
	[InlineData("return_to", "https://hub.example/api/steam/link/callback?state=other")]
	[InlineData("signed", "op_endpoint,claimed_id,identity,return_to,response_nonce")]
	[InlineData("sig", "")]
	[InlineData("response_nonce", "2026-12-25T11:49:59Zx")]
	[InlineData("response_nonce", "2026-12-25T12:05:01Zx")]
	[InlineData("response_nonce", "yesterday")]
	public void Should_reject_a_wrong_field(string name, string value)
	{
		var parameters = Valid();
		parameters[$"openid.{name}"] = value;

		Assert.Null(SteamOpenIdAssertionValidator.Validate(parameters, ReturnTo, Now));
	}

	[Theory]
	[InlineData("http://steamcommunity.com/openid/id/76561198012345678")]
	[InlineData("https://evil.example/openid/id/76561198012345678")]
	[InlineData("https://steamcommunity.com/openid/id/76561198012345678/")]
	[InlineData("https://steamcommunity.com/openid/id/76561198012345678\n")]
	[InlineData("https://steamcommunity.com/openid/id/7656119801234567")]
	[InlineData("https://steamcommunity.com/openid/id/76561197960265727")]
	public void Should_reject_a_wrong_claimed_id(string claimedId)
	{
		var parameters = Valid();
		parameters["openid.claimed_id"] = claimedId;
		parameters["openid.identity"] = claimedId;

		Assert.Null(SteamOpenIdAssertionValidator.Validate(parameters, ReturnTo, Now));
	}

	[Fact]
	public void Should_reject_an_identity_that_differs_from_the_claimed_id()
	{
		var parameters = Valid();
		parameters["openid.identity"] = "https://steamcommunity.com/openid/id/76561198000000001";

		Assert.Null(SteamOpenIdAssertionValidator.Validate(parameters, ReturnTo, Now));
	}


	[Theory]
	[InlineData("mode", "error")]
	[InlineData("op_endpoint", "https://steamcommunity.com//openid/login")]
	[InlineData("return_to", "https://evil.example/api/steam/link/callback?state=abc")]
	[InlineData("return_to", "https://hub.example:444/api/steam/link/callback?state=abc")]
	[InlineData("return_to", "https://hub.example/other?state=abc")]
	[InlineData("return_to", "https://hub.example/api/steam/link/callback?state=abc&x=1")]
	[InlineData("signed", "claimed_id,identity,return_to,response_nonce,assoc_handle")]
	[InlineData("signed", "op_endpoint,identity,return_to,response_nonce,assoc_handle")]
	[InlineData("signed", "op_endpoint,claimed_id,return_to,response_nonce,assoc_handle")]
	[InlineData("signed", "op_endpoint,claimed_id,identity,response_nonce,assoc_handle")]
	[InlineData("signed", "op_endpoint,claimed_id,identity,return_to,assoc_handle")]
	public void Should_reject_more_wrong_fields(string name, string value) => Should_reject_a_wrong_field(name, value);

	[Fact]
	public void Should_reject_a_missing_mode()
	{
		var parameters = Valid();
		parameters.Remove("openid.mode");

		Assert.Null(SteamOpenIdAssertionValidator.Validate(parameters, ReturnTo, Now));
	}

	[Theory]
	[InlineData("https://steamcommunity.com/openid/id/765611980123456789")]
	[InlineData("https://steamcommunity.com/openid/id/76561198012345678#x")]
	[InlineData("https://steamcommunity.com/openid/id/7656119801234567\u0668")]
	[InlineData("https://steamcommunity.com/openid/id/76561202255233024")]
	public void Should_reject_more_wrong_claimed_ids(string claimedId) => Should_reject_a_wrong_claimed_id(claimedId);

	[Theory]
	[InlineData("76561197960265728")]
	[InlineData("76561200000000000")]
	[InlineData("76561202255233023")]
	public void Should_accept_the_ends_of_the_account_range(string id)
	{
		var parameters = Valid();
		parameters["openid.claimed_id"] = parameters["openid.identity"] = $"https://steamcommunity.com/openid/id/{id}";

		Assert.Equal(id, SteamOpenIdAssertionValidator.Validate(parameters, ReturnTo, Now));
	}

	#endregion

	#region Private Methods

	private static Dictionary<string, string> Valid() => new()
	{
		["openid.ns"] = SteamOpenIdAssertionValidator.Namespace,
		["openid.mode"] = "id_res",
		["openid.op_endpoint"] = SteamOpenIdAssertionValidator.Endpoint,
		["openid.return_to"] = ReturnTo,
		["openid.claimed_id"] = $"https://steamcommunity.com/openid/id/{SteamId}",
		["openid.identity"] = $"https://steamcommunity.com/openid/id/{SteamId}",
		["openid.signed"] = "signed,op_endpoint,claimed_id,identity,return_to,response_nonce,assoc_handle",
		["openid.sig"] = "a+b/c=",
		["openid.response_nonce"] = "2026-12-25T11:59:00Zunique",
	};

	#endregion
}
