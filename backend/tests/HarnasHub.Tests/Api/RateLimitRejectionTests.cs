using System.Threading.RateLimiting;
using HarnasHub.Api.Common;
using HarnasHub.Core.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace HarnasHub.Tests.Api;

public class RateLimitRejectionTests
{
	#region Public Methods

	[Fact]
	public async Task A_rejected_return_from_steam_goes_back_into_the_app()
	{
		var services = new ServiceCollection()
			.Configure<SteamOpenIdSettings>(o => o.FrontendUrl = "https://hub.example/")
			.AddApiRateLimiting()
			.BuildServiceProvider();
		var context = new DefaultHttpContext { RequestServices = services };
		context.Request.Path = SteamOpenIdSettings.CallbackPath;
		using var limiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 0 });
		var options = services.GetRequiredService<IOptions<RateLimiterOptions>>().Value;

		await options.OnRejected!(new OnRejectedContext { HttpContext = context, Lease = limiter.AttemptAcquire() }, CancellationToken.None);

		Assert.Equal(302, context.Response.StatusCode);
		Assert.Equal("https://hub.example/settings/steam#error=too_many", context.Response.Headers.Location);
	}

	#endregion
}
