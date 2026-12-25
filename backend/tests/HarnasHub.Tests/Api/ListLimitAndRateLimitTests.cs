using System.Net;
using HarnasHub.Api.Common;
using HarnasHub.Core.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace HarnasHub.Tests.Api;

public class ListLimitAndRateLimitTests
{
	[Fact]
	public async Task Should_send_the_list_limit_and_answer_429_with_retry_after()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Logging.ClearProviders();
		builder.WebHost.UseUrls("http://127.0.0.1:0");
		builder.Services.AddApiRateLimiting();
		builder.Services.Configure<DiscordOAuthSettings>(_ => { });
		await using var app = builder.Build();
		app.UseRateLimiter();
		app.MapGet("/list", () => Results.Ok()).WithListLimit(500).RequireRateLimiting(RateLimitPolicies.Export);
		await app.StartAsync();
		using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

		var first = await client.GetAsync("/list");
		var last = first;
		for (var i = 0; i < 10; i++)
		{
			last = await client.GetAsync("/list");
		}

		Assert.Equal("500", Assert.Single(first.Headers.GetValues(ListLimitExtensions.HeaderName)));
		Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);
		Assert.NotNull(last.Headers.RetryAfter);
		Assert.Contains("Zbyt wiele", await last.Content.ReadAsStringAsync());
	}
}
