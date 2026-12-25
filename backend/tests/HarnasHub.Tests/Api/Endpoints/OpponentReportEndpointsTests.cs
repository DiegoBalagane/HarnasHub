#region Usings

using HarnasHub.Api.Endpoints.OpponentReport;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Xunit;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>The whole team reads the report; generating a summary and searching FACEIT are for Coach and Manager.</summary>
public class OpponentReportEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("GET", "/demo-insights", "Player", true)]
	[InlineData("GET", "/ai-summary", "Player", true)]
	[InlineData("POST", "/ai-summary", "Player", false)]
	[InlineData("POST", "/ai-summary", "Coach", true)]
	[InlineData("POST", "/ai-summary", "Manager", true)]
	[InlineData("POST", "/players/faceit-lookup", "Player", false)]
	[InlineData("POST", "/players/faceit-lookup", "Coach", true)]
	[InlineData("POST", "/players/faceit-lookup", "Manager", true)]
	public async Task Route_access_depends_on_the_role(string method, string path, string role, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options => options.AddPolicy("TeamMember", p => p.RequireAuthenticatedUser()));
		await using var app = builder.Build();
		OpponentReportEndpoints.MapEndpoints(app);
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var policies = app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var endpoint = Assert.Single(((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>(),
			e => e.RoutePattern.RawText!.EndsWith(path, StringComparison.Ordinal)
				&& e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(method));
		var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
			endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());

		Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded);
	}

	#endregion
}
