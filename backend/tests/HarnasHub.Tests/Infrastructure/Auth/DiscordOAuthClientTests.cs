using System.Net;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Auth;

public class DiscordOAuthClientTests
{
	[Theory]
	[InlineData(HttpStatusCode.BadRequest, "{\"error\":\"invalid_grant\"}", "Auth.DiscordExchangeFailed")]
	[InlineData(HttpStatusCode.Unauthorized, "{\"error\":\"invalid_client\"}", "Auth.DiscordMisconfigured")]
	[InlineData(HttpStatusCode.BadRequest, "{\"error\":\"invalid_grant\",\"error_description\":\"Invalid redirect_uri\"}", "Auth.DiscordMisconfigured")]
	[InlineData(HttpStatusCode.TooManyRequests, "{}", "Auth.DiscordUnavailable")]
	[InlineData(HttpStatusCode.BadGateway, "<html>", "Auth.DiscordUnavailable")]
	[InlineData(HttpStatusCode.OK, "<html>", "Auth.DiscordUnavailable")]
	public async Task Should_name_the_reason_of_a_failed_exchange(HttpStatusCode status, string body, string code)
	{
		var client = new DiscordOAuthClient(
			new HttpClient(new StubHandler(status, body)),
			Options.Create(new DiscordOAuthSettings()),
			NullLogger<DiscordOAuthClient>.Instance);

		var result = await client.ExchangeCodeAsync("code");

		Assert.Equal(code, result.FirstError.Code);
	}

	private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			Task.FromResult(new HttpResponseMessage(status)
			{
				Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
			});
	}
}
