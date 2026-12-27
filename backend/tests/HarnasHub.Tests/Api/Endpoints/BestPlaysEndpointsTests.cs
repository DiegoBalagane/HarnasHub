#region Usings

using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints.BestPlays;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>Generating best plays is for the staff only and rate limited like other demo work.</summary>
public class BestPlaysEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("Player", false)]
	[InlineData("Guest", false)]
	[InlineData("Coach", true)]
	[InlineData("Manager", true)]
	public async Task Only_coach_or_manager_generates(string role, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options =>
			options.AddPolicy(AuthorizationPolicies.TeamMember, policy => policy.RequireAuthenticatedUser()));
		await using var app = builder.Build();
		BestPlaysEndpoints.MapEndpoints(app);
		var endpoint = Assert.Single(
			((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>());
		var policy = await AuthorizationPolicy.CombineAsync(
			app.Services.GetRequiredService<IAuthorizationPolicyProvider>(),
			endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
			endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var result = await app.Services.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, policy!);

		Assert.Equal(allowed, result.Succeeded);
		Assert.Equal("/api/best-plays/generate", endpoint.RoutePattern.RawText);
		Assert.Equal(RateLimitPolicies.Demo, endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()!.PolicyName);
	}

	#endregion
}
