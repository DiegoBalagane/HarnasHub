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

/// <summary>Only Coach and Manager may read, write or export insight ratings.</summary>
public class InsightRatingsEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData(new[] { "Player" }, false)]
	[InlineData(new[] { "Guest" }, false)]
	[InlineData(new[] { "Player", "Coach" }, true)]
	[InlineData(new[] { "Manager" }, true)]
	public async Task Every_route_requires_coach_or_manager(string[] roles, bool allowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization();
		await using var app = builder.Build();
		InsightRatingsEndpoints.MapEndpoints(app);
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var user = new ClaimsPrincipal(new ClaimsIdentity(roles.Select(r => new Claim(ClaimTypes.Role, r)), "test"));

		var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).ToList();

		Assert.Equal(6, endpoints.Count);
		foreach (var endpoint in endpoints)
		{
			var policy = Assert.Single(endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
			var result = await authorization.AuthorizeAsync(user, null, policy);
			Assert.Equal(allowed, result.Succeeded);
		}
	}

	#endregion
}
