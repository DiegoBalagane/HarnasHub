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

/// <summary>Best plays and the replays behind them are for the staff only; generating is rate limited like other demo
/// work.</summary>
public class BestPlaysEndpointsTests
{
	#region Private Fields

	private const string Generate = "/api/best-plays/generate";
	private const string Replay = "/api/best-plays/demos/{demoId:guid}/rounds/{roundNumber:int}/replay";

	#endregion

	#region Public Methods

	[Theory]
	[InlineData("Player", Generate, false)]
	[InlineData("Guest", Generate, false)]
	[InlineData("Coach", Generate, true)]
	[InlineData("Manager", Generate, true)]
	[InlineData("Player", Replay, false)]
	[InlineData("Guest", Replay, false)]
	[InlineData("Coach", Replay, true)]
	[InlineData("Manager", Replay, true)]
	public async Task Only_coach_or_manager_is_let_in(string role, string route, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options =>
			options.AddPolicy(AuthorizationPolicies.TeamMember, policy => policy.RequireAuthenticatedUser()));
		await using var app = builder.Build();
		BestPlaysEndpoints.MapEndpoints(app);
		var endpoint = Assert.Single(
			((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>(),
			e => e.RoutePattern.RawText == route);
		var policy = await AuthorizationPolicy.CombineAsync(
			app.Services.GetRequiredService<IAuthorizationPolicyProvider>(),
			endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
			endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var result = await app.Services.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, policy!);

		Assert.Equal(allowed, result.Succeeded);
		Assert.Equal(
			route == Generate ? RateLimitPolicies.Demo : null, endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName);
	}

	#endregion
}
