using HarnasHub.Api.Endpoints.Roster;
using HarnasHub.Api.Endpoints.SteamLink;
using HarnasHub.Core.Options;
using HarnasHub.Tests.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HarnasHub.Tests.Api.Endpoints;

public class SteamLinkEndpointsTests
{
	#region Public Methods

	[Fact]
	public void Should_forward_only_the_state_and_openid_fields_escaped()
	{
		var fragment = Fragment("?state=a%20b&openid.mode=id_res&openid.return_to=https%3A%2F%2Fx%2F&utm=1&token=2");

		Assert.Equal("state=a%20b&openid.mode=id_res&openid.return_to=https%3A%2F%2Fx%2F", fragment);
	}

	[Theory]
	[InlineData("?openid.mode=id_res&openid.mode=cancel")]
	[InlineData("?state=1&state=2")]
	public void Should_mark_a_repeated_field_as_invalid(string query) => Assert.Equal("error=invalid", Fragment(query));

	[Fact]
	public void Should_mark_oversized_input_as_invalid()
	{
		var tooMany = "?state=s&" + string.Join("&", Enumerable.Range(0, 31).Select(i => $"openid.f{i}=1"));

		Assert.Equal("error=invalid", Fragment(tooMany));
		Assert.Equal("error=invalid", Fragment("?openid." + new string('k', 64) + "=1"));
		Assert.Equal("error=invalid", Fragment("?openid.sig=" + new string('v', 2049)));
		Assert.NotEqual("error=invalid", Fragment("?openid.sig=" + new string('v', 2048)));
	}

	[Fact]
	public async Task Callback_redirects_to_the_configured_app_whatever_the_host_header_says()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<int>(0));
		builder.Services.Configure<SteamOpenIdSettings>(o => o.FrontendUrl = "https://hub.example/");
		await using var app = builder.Build();
		SteamLinkEndpoints.MapEndpoints(app);
		var context = new DefaultHttpContext { RequestServices = app.Services };
		context.Request.Method = "GET";
		context.Request.Host = new HostString("evil.example");
		context.Request.QueryString = new QueryString("?state=s&openid.mode=id_res");

		await Find(app, "/api/steam/link/callback", "GET").RequestDelegate!(context);

		Assert.Equal(302, context.Response.StatusCode);
		Assert.Equal("https://hub.example/settings/steam#state=s&openid.mode=id_res", context.Response.Headers.Location);
	}

	[Theory]
	[InlineData("/api/steam/link/start", "POST", true)]
	[InlineData("/api/steam/link/complete", "POST", true)]
	[InlineData("/api/steam/link/callback", "GET", false)]
	public async Task Only_the_callback_is_anonymous(string route, string method, bool authorized)
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<int>(0));
		await using var app = builder.Build();
		SteamLinkEndpoints.MapEndpoints(app);

		var endpoint = Find(app, route, method);

		Assert.Equal(authorized, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count > 0);
	}

	[Fact]
	public async Task The_removed_self_service_number_entry_answers_gone()
	{
		var builder = WebApplication.CreateBuilder();
		builder.Services.AddSingleton<ISender>(new TestSender<int>(0));
		await using var app = builder.Build();
		RosterEndpoints.MapEndpoints(app);
		var context = new DefaultHttpContext { RequestServices = app.Services };
		context.Request.Method = "PATCH";
		context.Response.Body = new MemoryStream();

		await Find(app, "/api/roster/me/steam-id", "PATCH").RequestDelegate!(context);

		Assert.Equal(410, context.Response.StatusCode);
	}

	#endregion

	#region Private Methods

	private static string Fragment(string query)
	{
		var context = new DefaultHttpContext();
		context.Request.QueryString = new QueryString(query);

		return SteamLinkEndpoints.BuildFragment(context.Request.Query);
	}

	private static RouteEndpoint Find(WebApplication app, string route, string method) =>
		Assert.Single(
			((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>(),
			e => e.RoutePattern.RawText == route && e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(method));

	#endregion
}
