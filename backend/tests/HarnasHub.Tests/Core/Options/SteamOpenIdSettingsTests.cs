using HarnasHub.Core.Options;
using Xunit;

namespace HarnasHub.Tests.Settings;

public class SteamOpenIdSettingsTests
{
	#region Public Methods

	[Theory]
	[InlineData("", "", false)]
	[InlineData("https://hub.example/api/steam/link/callback", "", false)]
	[InlineData("https://hub.example/api/steam/link/callback", "https://app.example", false)]
	[InlineData("http://localhost:5000/api/steam/link/callback", "http://localhost:5173", true)]
	public void Should_accept_a_proper_address(string returnUrl, string frontendUrl, bool allowHttp) =>
		new SteamOpenIdSettings { ReturnUrl = returnUrl, FrontendUrl = frontendUrl }.Validate(allowHttp);

	[Theory]
	[InlineData("http://hub.example/api/steam/link/callback", "")]
	[InlineData("/api/steam/link/callback", "")]
	[InlineData("https://hub.example/other", "")]
	[InlineData("https://hub.example/api/steam/link/callback?x=1", "")]
	[InlineData("https://hub.example/api/steam/link/callback#x", "")]
	[InlineData("https://user@hub.example/api/steam/link/callback", "")]
	[InlineData("", "http://app.example")]
	[InlineData("", "https://app.example?x=1")]
	[InlineData("", "not-an-address")]
	public void Should_stop_the_start_on_a_malformed_address(string returnUrl, string frontendUrl) =>
		Assert.Throws<InvalidOperationException>(() =>
			new SteamOpenIdSettings { ReturnUrl = returnUrl, FrontendUrl = frontendUrl }.Validate(allowHttp: false));

	#endregion
}
