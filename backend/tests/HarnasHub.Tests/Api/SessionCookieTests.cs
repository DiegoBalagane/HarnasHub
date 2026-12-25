using HarnasHub.Api.Common;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace HarnasHub.Tests.Api;

public class SessionCookieTests
{
	#region Public Methods

	[Theory]
	[InlineData("GET", "/api/roster", "https://evil.example", true)]
	[InlineData("POST", "/api/tasks", "", true)]
	[InlineData("POST", "/api/tasks", "https://hub.example", true)]
	[InlineData("POST", "/api/tasks", "http://localhost:5173", true)]
	[InlineData("POST", "/api/tasks", "https://evil.example", false)]
	[InlineData("DELETE", "/api/tasks/1", "https://hub.example.evil.example", false)]
	[InlineData("POST", "/api/tasks", "null", false)]
	[InlineData("GET", "/hubs/team", "https://evil.example", false)]
	public void Should_trust_the_cookie_only_for_requests_of_the_app_itself(string method, string path, string origin, bool trusted)
	{
		var request = new DefaultHttpContext().Request;
		request.Method = method;
		request.Path = path;
		request.Host = new HostString("hub.example");
		if (origin.Length > 0)
		{
			request.Headers.Origin = origin;
		}

		Assert.Equal(trusted, SessionCookie.IsTrustedRequest(request, ["http://localhost:5173"]));
	}

	#endregion
}
