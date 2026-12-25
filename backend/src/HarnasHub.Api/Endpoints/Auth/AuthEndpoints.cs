using ErrorOr;
using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Auth.DiscordLogin;
using HarnasHub.Application.Features.Auth.LogoutEverywhere;
using HarnasHub.Application.Features.Auth.RefreshSession;
using HarnasHub.Application.Features.Auth.Shared;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace HarnasHub.Api.Endpoints.Auth;

/// <summary>"Sign in with Discord" and session endpoints under /api/auth.</summary>
public class AuthEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		// No role requirement — deliberately open to every authenticated user, Guest included, so a
		// freshly-promoted account can pick up its new role without a full Discord relogin (see RefreshSessionHandler).
		app.MapPost("/api/auth/refresh", async (HttpContext http, ISender sender, IOptions<JwtSettings> jwt, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new RefreshSessionCommand(), cancellationToken);

			return result.Match(
				success =>
				{
					SessionCookie.Write(http, success.AccessToken, jwt.Value.ExpiryMinutes);
					return Results.Ok(SessionResponse.From(success));
				},
				errors => errors.ToProblemResult());
		}).WithTags("Auth").RequireAuthorization().RequireRateLimiting(RateLimitPolicies.SessionRefresh);

		// "Sign out everywhere": any signed-in account, Guest included. The session cookie counts only from a trusted origin.
		app.MapPost("/api/auth/logout-all", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new LogoutEverywhereCommand(), cancellationToken);

			return result.Match(
				_ =>
				{
					SessionCookie.Delete(http);
					return Results.NoContent();
				},
				errors => errors.ToProblemResult());
		}).WithTags("Auth").RequireAuthorization().RequireRateLimiting(RateLimitPolicies.SessionRefresh);

		// Anonymous, so an expired session can still be cleared; another site cannot sign the user out.
		app.MapPost("/api/auth/logout", (HttpContext http, IConfiguration configuration) =>
		{
			if (SessionCookie.IsTrustedRequest(http.Request, configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []))
			{
				SessionCookie.Delete(http);
			}

			return Results.NoContent();
		}).WithTags("Auth");

		var group = app.MapGroup("/api/auth/discord").WithTags("Auth").RequireRateLimiting(RateLimitPolicies.SignIn);

		group.MapGet("/login", (HttpContext http, IOptions<DiscordOAuthSettings> settings) =>
		{
			var options = settings.Value;

			// Anti-CSRF "state": random value bound to this browser via a short-lived cookie and echoed back by Discord.
			var state = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
			http.Response.Cookies.Append(OAuthStateCookie, state, new CookieOptions
			{
				HttpOnly = true,
				Secure = http.Request.IsHttps,
				SameSite = SameSiteMode.Lax,
				MaxAge = TimeSpan.FromMinutes(10),
				Path = "/api/auth/discord"
			});

			var authorizeUrl = QueryHelpers.AddQueryString("https://discord.com/oauth2/authorize", new Dictionary<string, string?>
			{
				["client_id"] = options.ClientId,
				["redirect_uri"] = options.RedirectUri,
				["response_type"] = "code",
				["scope"] = "identify guilds",
				["state"] = state
			});

			return Results.Redirect(authorizeUrl);
		});

		group.MapGet("/callback", async (HttpContext http, string? code, string? error, string? state, ISender sender, IOptions<DiscordOAuthSettings> settings, IOptions<JwtSettings> jwt, CancellationToken cancellationToken) =>
		{
			var frontendUrl = settings.Value.FrontendCallbackUrl;

			var expectedState = http.Request.Cookies[OAuthStateCookie];
			http.Response.Cookies.Delete(OAuthStateCookie, new CookieOptions { Path = "/api/auth/discord" });

			if (error is not null || code is null)
			{
				// Only "access_denied" means the person refused; anything else is a failure.
				var reason = error is null or "access_denied" ? "discord_denied" : "discord_failed";
				return Results.Redirect($"{frontendUrl}/login?error={reason}");
			}

			if (!IsStateValid(expectedState, state))
			{
				return Results.Redirect($"{frontendUrl}/login?error=discord_state");
			}

			var result = await sender.Send(new DiscordLoginCommand(code), cancellationToken);

			return result.Match(
				success =>
				{
					SessionCookie.Write(http, success.AccessToken, jwt.Value.ExpiryMinutes);
					return Results.Redirect($"{frontendUrl}/auth/callback");
				},
				errors => Results.Redirect($"{frontendUrl}/login?error={LoginErrorCode(errors[0])}"));
		});
	}

	/// <summary>Compares the OAuth state cookie with the state echoed by Discord in constant time; both must be present.</summary>
	public static bool IsStateValid(string? expected, string? actual)
	{
		if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(actual))
		{
			return false;
		}

		return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
			System.Text.Encoding.UTF8.GetBytes(expected),
			System.Text.Encoding.UTF8.GetBytes(actual));
	}

	#endregion

	#region Private Methods

	/// <summary>The `?error=` value the login page turns into a message.</summary>
	private static string LoginErrorCode(Error error) =>
		error == AuthErrors.DiscordUnavailable ? "discord_unavailable"
		: error == AuthErrors.DiscordNotMember ? "discord_not_member"
		: error == AuthErrors.DiscordMisconfigured ? "discord_config"
		: "discord_failed";

	#endregion

	#region Private Fields

	private const string OAuthStateCookie = "hh_oauth_state";

	#endregion
}
