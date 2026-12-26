#region Usings

using System.Net;
using HarnasHub.Api.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Tests.Api;

/// <summary>Runs the guard next to the real SPA file fallback on a local host.</summary>
public class UnknownApiFallbackTests
{
	#region Public Methods

	[Theory]
	[InlineData("GET", "/api/nope", HttpStatusCode.NotFound, "application/problem+json")]
	// Never answered with the page: routing already refuses other methods, as it does on a known route.
	[InlineData("POST", "/api/nope/deeper", HttpStatusCode.MethodNotAllowed, null)]
	[InlineData("GET", "/api", HttpStatusCode.NotFound, "application/problem+json")]
	[InlineData("GET", "/api/known", HttpStatusCode.OK, "text/plain")]
	[InlineData("POST", "/api/known", HttpStatusCode.MethodNotAllowed, null)]
	[InlineData("GET", "/apiary", HttpStatusCode.OK, "text/html")]
	[InlineData("GET", "/results/42", HttpStatusCode.OK, "text/html")]
	public async Task Request_IsAnsweredByTheRightRoute(string method, string path, HttpStatusCode status, string? contentType)
	{
		var webRoot = Directory.CreateTempSubdirectory();
		await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "index.html"), "<html></html>");
		var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot.FullName });
		builder.WebHost.UseUrls("http://127.0.0.1:0");

		await using var app = builder.Build();
		app.UseUnknownApiNotFound();
		app.MapGet("/api/known", () => "ok");
		app.MapFallbackToFile(UnknownApiFallback.SpaPattern, "index.html");
		await app.StartAsync();

		var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
		using var client = new HttpClient { BaseAddress = new Uri(address) };

		var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

		Assert.Equal(status, response.StatusCode);
		Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
		webRoot.Delete(recursive: true);
	}

	#endregion
}
