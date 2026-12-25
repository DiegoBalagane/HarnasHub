#region Usings

using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints.Admin;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>Every endpoint of the pro demo tab is for Managers only; uploading is rate limited.</summary>
public class ProDemoEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("Player", false)]
	[InlineData("Coach", false)]
	[InlineData("Guest", false)]
	[InlineData("Manager", true)]
	public async Task Every_pro_demo_endpoint_requires_a_manager(string role, bool allowed)
	{
		await using var app = Build();
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var policies = app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
		var endpoints = Endpoints(app);

		Assert.Equal(8, endpoints.Count);
		foreach (var endpoint in endpoints)
		{
			var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
				endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());

			Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded);
		}
	}

	[Fact]
	public async Task Uploading_uses_the_demo_rate_limit()
	{
		await using var app = Build();

		var limited = Endpoints(app)
			.Where(e => e.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == RateLimitPolicies.Demo)
			.Select(e => e.RoutePattern.RawText);

		Assert.Equal(["/api/admin/pro-demos/"], limited);
	}

	#endregion

	#region Private Methods

	private static WebApplication Build()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization();
		var app = builder.Build();
		ProDemoEndpoints.MapEndpoints(app);
		return app;
	}

	private static List<RouteEndpoint> Endpoints(WebApplication app) =>
		((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>().ToList();

	#endregion
}
