#region Usings

using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints.Voice;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>A guest reaches nothing; a player listens and removes their own voice; the rest is for the staff.</summary>
public class VoiceEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("GET", "/api/voice/status", true)]
	[InlineData("GET", "/api/voice/recordings", true)]
	[InlineData("GET", "/api/voice/recordings/{id:guid}", true)]
	[InlineData("DELETE", "/api/voice/tracks/{id:guid}", true)]
	[InlineData("DELETE", "/api/voice/my-tracks", true)]
	[InlineData("POST", "/api/voice/recordings", false)]
	[InlineData("POST", "/api/voice/recordings/stop", false)]
	[InlineData("PATCH", "/api/voice/recordings/{id:guid}", false)]
	[InlineData("DELETE", "/api/voice/recordings/{id:guid}", false)]
	[InlineData("PATCH", "/api/voice/tracks/{id:guid}", false)]
	[InlineData("GET", "/api/voice/speakers", false)]
	[InlineData("PATCH", "/api/voice/speakers/{id:guid}", false)]
	public async Task Guest_is_refused_and_a_player_gets_only_the_listening_side(string method, string route, bool playerAllowed)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options =>
			options.AddPolicy(AuthorizationPolicies.TeamMember, p => p.RequireRole("Player", "Coach", "Manager")));
		await using var app = builder.Build();
		VoiceEndpoints.MapEndpoints(app);
		var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
			.Single(e => e.RoutePattern.RawText!.Replace("//", "/").TrimEnd('/') == route
				&& e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
		var policy = await AuthorizationPolicy.CombineAsync(
			app.Services.GetRequiredService<IAuthorizationPolicyProvider>(),
			endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
			endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();

		async Task<bool> Allows(string role)
		{
			var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
			return (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded;
		}

		Assert.False(await Allows("Guest"));
		Assert.Equal(playerAllowed, await Allows("Player"));
		Assert.True(await Allows("Coach"));
		Assert.True(await Allows("Manager"));
	}

	#endregion
}
