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

/// <summary>The team reads key moments; only Coach and Manager change what is shared.</summary>
public class KeyMomentsEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("GET", "Player", true)]
	[InlineData("GET", "Coach", true)]
	[InlineData("GET", "Manager", true)]
	[InlineData("PUT", "Player", false)]
	[InlineData("PUT", "Coach", true)]
	[InlineData("PUT", "Manager", true)]
	[InlineData("DELETE", "Player", false)]
	[InlineData("DELETE", "Coach", true)]
	[InlineData("DELETE", "Manager", true)]
	public async Task Each_route_allows_the_right_roles(string method, string role, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options => options.AddPolicy("TeamMember", p => p.RequireAuthenticatedUser()));
		await using var app = builder.Build();
		KeyMomentsEndpoints.MapEndpoints(app);
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var policies = app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var endpoint = Assert.Single(((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints)
			.OfType<RouteEndpoint>(),
			e => e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));

		var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
			endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
		Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded);
	}

	#endregion
}
