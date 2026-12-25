using System.Net;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Auth;

public class SteamOpenIdClientTests
{
	#region Private Fields

	private const string Valid = "ns:http://specs.openid.net/auth/2.0\nis_valid:true\n";

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_ask_the_fixed_endpoint_once_with_the_fields_unchanged()
	{
		var handler = new StubHandler(HttpStatusCode.OK, Valid);

		var result = await Create(handler).ConfirmAsync(
			new Dictionary<string, string> { ["openid.mode"] = "id_res", ["openid.sig"] = "a+b/c=" }, CancellationToken.None);

		Assert.Equal(SteamVerification.Confirmed, result);
		Assert.Equal(1, handler.Calls);
		Assert.Equal(SteamOpenIdAssertionValidator.Endpoint, handler.Address);
		Assert.Contains("openid.mode=check_authentication", handler.Body);
		Assert.Contains("openid.sig=a%2Bb%2Fc%3D", handler.Body);
	}

	[Theory]
	[InlineData(HttpStatusCode.OK, "ns:http://specs.openid.net/auth/2.0\nis_valid:false\n", SteamVerification.Rejected)]
	[InlineData(HttpStatusCode.OK, "ns:http://specs.openid.net/auth/2.0\nis_valid:trueish\n", SteamVerification.Rejected)]
	[InlineData(HttpStatusCode.OK, "is_valid:true\n", SteamVerification.Rejected)]
	[InlineData(HttpStatusCode.Found, Valid, SteamVerification.Rejected)]
	[InlineData(HttpStatusCode.InternalServerError, Valid, SteamVerification.Unavailable)]
	[InlineData(HttpStatusCode.TooManyRequests, Valid, SteamVerification.Unavailable)]
	public async Task Should_confirm_only_an_exact_positive_answer(HttpStatusCode status, string body, SteamVerification expected)
	{
		var result = await Create(new StubHandler(status, body))
			.ConfirmAsync(new Dictionary<string, string>(), CancellationToken.None);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData("ns:http://specs.openid.net/auth/2.0\n")]
	[InlineData("ns:http://specs.openid.net/auth/2.0\nxis_valid:true\n")]
	[InlineData("<html>is_valid:true</html>")]
	public async Task Should_reject_an_answer_without_the_exact_line(string body)
	{
		var result = await Create(new StubHandler(HttpStatusCode.OK, body))
			.ConfirmAsync(new Dictionary<string, string>(), CancellationToken.None);

		Assert.Equal(SteamVerification.Rejected, result);
	}

	[Fact]
	public async Task Should_report_a_timeout_as_unavailable()
	{
		var result = await Create(new TimeoutHandler()).ConfirmAsync(new Dictionary<string, string>(), CancellationToken.None);

		Assert.Equal(SteamVerification.Unavailable, result);
	}

	[Fact]
	public void Should_send_the_realm_and_return_address_to_steam()
	{
		var url = Create(new StubHandler(HttpStatusCode.OK, Valid)).BuildAuthorizationUrl("abc");

		Assert.StartsWith(SteamOpenIdAssertionValidator.Endpoint + "?", url);
		Assert.Contains("openid.realm=https%3A%2F%2Fhub.example%2F", url);
		Assert.Contains("openid.return_to=https%3A%2F%2Fhub.example%2Fapi%2Fsteam%2Flink%2Fcallback%3Fstate%3Dabc", url);
	}

	#endregion

	#region Private Methods

	private static SteamOpenIdClient Create(HttpMessageHandler handler) => new(
		new HttpClient(handler),
		Options.Create(new SteamOpenIdSettings { ReturnUrl = "https://hub.example/api/steam/link/callback" }),
		TimeProvider.System,
		NullLogger<SteamOpenIdClient>.Instance);

	private sealed class TimeoutHandler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			throw new TaskCanceledException("timeout", new TimeoutException());
	}

	private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
	{
		public int Calls { get; private set; }
		public string? Address { get; private set; }
		public string Body { get; private set; } = string.Empty;

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Calls++;
			Address = request.RequestUri?.ToString();
			Body = await request.Content!.ReadAsStringAsync(cancellationToken);
			return new HttpResponseMessage(status) { Content = new StringContent(body) };
		}
	}

	#endregion
}
