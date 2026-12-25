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

/// <summary>Every endpoint of the model panel is for Managers only; the ones that start heavy work are rate limited.</summary>
public class ModelEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("Player", false)]
	[InlineData("Coach", false)]
	[InlineData("Guest", false)]
	[InlineData("Manager", true)]
	public async Task Every_model_endpoint_requires_a_manager(string role, bool allowed)
	{
		await using var app = Build();
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var policies = app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
		var endpoints = Endpoints(app);

		Assert.Equal(9, endpoints.Count);
		foreach (var endpoint in endpoints)
		{
			var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
				endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());

			Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded);
		}
	}

	[Fact]
	public async Task Analysis_and_training_use_the_demo_rate_limit()
	{
		await using var app = Build();

		var limited = Endpoints(app)
			.Where(e => e.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == RateLimitPolicies.Demo)
			.Select(e => e.RoutePattern.RawText);

		Assert.Equal(["/api/admin/model/demos", "/api/admin/model/train"], limited.Order());
	}

	#endregion

	#region Private Methods

	private static WebApplication Build()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization();
		var app = builder.Build();
		ModelEndpoints.MapEndpoints(app);
		return app;
	}

	private static List<RouteEndpoint> Endpoints(WebApplication app) =>
		((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>().ToList();

	#endregion
}
