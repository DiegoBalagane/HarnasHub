using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace HarnasHub.Api.Common;

/// <summary>
/// Carries the session token in an HttpOnly cookie, out of reach of page scripts. A cookie is sent by the browser on
/// its own, so it only counts for requests that could not have been made by another site (see <see cref="IsTrustedRequest"/>).
/// </summary>
public static class SessionCookie
{
	#region Public Fields

	public const string Name = "hh_session";

	#endregion

	#region Public Methods

	/// <summary>Sets (or renews) the session cookie for as long as the token is valid.</summary>
	public static void Write(HttpContext http, string token, int expiryMinutes) =>
		http.Response.Cookies.Append(Name, token, Options(http, TimeSpan.FromMinutes(expiryMinutes)));

	/// <summary>Removes the session cookie.</summary>
	public static void Delete(HttpContext http) => http.Response.Cookies.Delete(Name, Options(http, null));

	/// <summary>Takes the token from the cookie when the request brings no Authorization header of its own.</summary>
	public static void ReadInto(MessageReceivedContext context, IReadOnlyCollection<string> allowedOrigins)
	{
		var request = context.Request;

		if (context.Token is null && request.Headers.Authorization.Count == 0
			&& request.Cookies[Name] is { Length: > 0 } token && IsTrustedRequest(request, allowedOrigins))
		{
			context.Token = token;
		}
	}

	/// <summary>Reads are safe; anything that writes, and every hub request (a WebSocket is a GET), must not name a
	/// foreign Origin. Browsers always send Origin on those, so its absence means a non-browser client.</summary>
	public static bool IsTrustedRequest(HttpRequest request, IReadOnlyCollection<string> allowedOrigins)
	{
		var isRead = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method);
		var origin = request.Headers.Origin.ToString();

		if (origin.Length == 0 || (isRead && !request.Path.StartsWithSegments("/hubs")))
		{
			return true;
		}

		return allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
			|| (Uri.TryCreate(origin, UriKind.Absolute, out var uri)
				&& string.Equals(uri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase));
	}

	#endregion

	#region Private Methods

	private static CookieOptions Options(HttpContext http, TimeSpan? maxAge) => new()
	{
		HttpOnly = true,
		Secure = http.Request.IsHttps,
		SameSite = SameSiteMode.Lax,
		Path = "/",
		MaxAge = maxAge
	};

	#endregion
}
