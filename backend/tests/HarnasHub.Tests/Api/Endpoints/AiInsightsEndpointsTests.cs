#region Usings

using HarnasHub.Api.Endpoints.MatchAnalysis;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Xunit;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>Only Coach and Manager may read or generate the model-written findings.</summary>
public class AiInsightsEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("Player", false)]
	[InlineData("Coach", true)]
	[InlineData("Manager", true)]
	public async Task Ai_routes_require_coach_or_manager(string role, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options => options.AddPolicy("TeamMember", p => p.RequireAuthenticatedUser()));
		await using var app = builder.Build();
		MatchAnalysisEndpoints.MapEndpoints(app);
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var policies = app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints)
			.OfType<RouteEndpoint>()
			.Where(e => e.RoutePattern.RawText!.EndsWith("/insights/ai", StringComparison.Ordinal))
			.ToList();

		Assert.Equal(2, endpoints.Count);
		foreach (var endpoint in endpoints)
		{
			var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
				endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
			Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded);
		}
	}

	#endregion
}
