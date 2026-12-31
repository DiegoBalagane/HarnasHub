#region Usings

using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints.PlaybookRules;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>Who may read and who may write the team rules.</summary>
public class PlaybookRuleEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("Guest", "GET", false)]
	[InlineData("Player", "GET", true)]
	[InlineData("Player", "PUT", false)]
	[InlineData("Coach", "PUT", true)]
	[InlineData("Manager", "PUT", true)]
	public async Task Members_read_and_only_the_staff_write(string role, string method, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options =>
			options.AddPolicy(AuthorizationPolicies.TeamMember, p => p.RequireRole("Player", "Coach", "Manager")));
		await using var app = builder.Build();
		PlaybookRuleEndpoints.MapEndpoints(app);
		var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
			.Single(e => e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var policy = await AuthorizationPolicy.CombineAsync(
			app.Services.GetRequiredService<IAuthorizationPolicyProvider>(),
			endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
			endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
		var result = await app.Services.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, policy!);

		Assert.Equal(allowed, result.Succeeded);
	}

	#endregion
}
