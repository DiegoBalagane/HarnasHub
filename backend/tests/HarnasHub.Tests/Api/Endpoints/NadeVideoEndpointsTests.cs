#region Usings

using System.Net.Http.Headers;
using System.Security.Claims;
using HarnasHub.Api.Common;
using HarnasHub.Api.Endpoints.Nades;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Tests.Api.Endpoints;

/// <summary>Who reaches the video routes and what the upload route turns away before it reads a file.</summary>
public class NadeVideoEndpointsTests
{
	#region Public Methods

	[Theory]
	[InlineData("Guest", false)]
	[InlineData("Player", true)]
	public async Task Every_route_is_for_team_members_only(string role, bool allowed)
	{
		await using var app = Build();
		var authorization = app.Services.GetRequiredService<IAuthorizationService>();
		var policies = app.Services.GetRequiredService<IAuthorizationPolicyProvider>();
		var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

		var endpoints = Endpoints(app);

		Assert.Equal(5, endpoints.Count);
		foreach (var endpoint in endpoints)
		{
			var policy = await AuthorizationPolicy.CombineAsync(policies, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>());
			Assert.Equal(allowed, (await authorization.AuthorizeAsync(user, null, policy!)).Succeeded);
		}
	}

	[Fact]
	public async Task Only_the_upload_has_its_own_rate_limit()
	{
		await using var app = Build();

		var limited = Endpoints(app)
			.Where(e => e.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == RateLimitPolicies.NadeVideo)
			.ToList();

		var endpoint = Assert.Single(limited);
		Assert.Contains("POST", endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods);
	}

	[Theory]
	[InlineData((int)UploadLimits.MaxNadeVideoBytes + 1, 100)]
	[InlineData((int)UploadLimits.MaxNadeUploadRequestBytes + 1024 * 1024, 100)]
	[InlineData(100, (int)UploadLimits.MaxNadePosterBytes + 1)]
	public async Task A_file_over_the_limit_is_refused(int videoBytes, int posterBytes)
	{
		var status = await PostAsync(("video", new byte[videoBytes]), ("poster", new byte[posterBytes]));

		Assert.Equal(StatusCodes.Status400BadRequest, status);
	}

	[Theory]
	[InlineData("video")]
	[InlineData("video", "other")]
	[InlineData("video", "poster", "extra")]
	public async Task Exactly_a_video_and_a_poster_are_expected(params string[] names)
	{
		var status = await PostAsync(names.Select(name => (name, new byte[10])).ToArray());

		Assert.Equal(StatusCodes.Status400BadRequest, status);
	}

	#endregion

	#region Private Methods

	private static WebApplication Build()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<object>(new object()));
		builder.Services.AddAuthorization(options =>
			options.AddPolicy(AuthorizationPolicies.TeamMember, p => p.RequireRole("Player", "Coach", "Manager")));
		var app = builder.Build();
		NadeVideoEndpoints.MapEndpoints(app);
		return app;
	}

	private static List<RouteEndpoint> Endpoints(WebApplication app) =>
		((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>().ToList();

	private static async Task<int> PostAsync(params (string Name, byte[] Bytes)[] files)
	{
		await using var app = Build();
		var endpoint = Endpoints(app).Single(e =>
			e.RoutePattern.RawText == "/api/nades/{nadeId:guid}/video"
			&& e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains("POST"));

		using var content = new MultipartFormDataContent();
		foreach (var (name, bytes) in files)
		{
			content.Add(new ByteArrayContent(bytes) { Headers = { ContentType = new MediaTypeHeaderValue("video/mp4") } }, name, name);
		}

		using var body = new MemoryStream(await content.ReadAsByteArrayAsync());
		var context = new DefaultHttpContext { RequestServices = app.Services };
		context.Request.Method = "POST";
		context.Request.ContentType = content.Headers.ContentType!.ToString();
		context.Request.ContentLength = body.Length;
		context.Request.Body = body;
		context.Request.RouteValues["nadeId"] = Guid.NewGuid().ToString();
		context.Response.Body = new MemoryStream();

		await endpoint.RequestDelegate!(context);

		return context.Response.StatusCode;
	}

	#endregion
}
