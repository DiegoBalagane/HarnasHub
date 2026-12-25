using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Auth.Shared;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HarnasHub.Infrastructure.Auth;

/// <summary>Exchanges a Discord OAuth2 authorization code for the caller's profile via Discord's own API.</summary>
public class DiscordOAuthClient(HttpClient httpClient, IOptions<DiscordOAuthSettings> settings, ILogger<DiscordOAuthClient> logger)
	: IDiscordOAuthClient
{
	#region Public Methods

	public async Task<ErrorOr<DiscordProfile>> ExchangeCodeAsync(string code, CancellationToken cancellationToken = default)
	{
		try
		{
			return await ExchangeAsync(code, cancellationToken);
		}
		catch (Exception exception) when (exception is HttpRequestException or JsonException
			|| (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
		{
			// No connection, a timeout or a body that is not JSON.
			logger.LogWarning(exception, "Discord nie odpowiedział poprawnie podczas logowania");
			return AuthErrors.DiscordUnavailable;
		}
	}

	#endregion

	#region Private Methods

	private async Task<ErrorOr<DiscordProfile>> ExchangeAsync(string code, CancellationToken cancellationToken)
	{
		var options = settings.Value;

		using var tokenResponse = await httpClient.PostAsync(
			"https://discord.com/api/oauth2/token",
			new FormUrlEncodedContent(new Dictionary<string, string>
			{
				["client_id"] = options.ClientId,
				["client_secret"] = options.ClientSecret,
				["grant_type"] = "authorization_code",
				["code"] = code,
				["redirect_uri"] = options.RedirectUri
			}),
			cancellationToken);

		if (!tokenResponse.IsSuccessStatusCode)
		{
			return await TokenFailureAsync(tokenResponse, cancellationToken);
		}

		var token = await tokenResponse.Content.ReadFromJsonAsync<DiscordTokenResponse>(cancellationToken: cancellationToken);

		if (token is null)
		{
			return AuthErrors.DiscordExchangeFailed;
		}

		using var userResponse = await GetAsync("https://discord.com/api/users/@me", token.AccessToken, cancellationToken);

		if (!userResponse.IsSuccessStatusCode)
		{
			logger.LogWarning("Pobranie profilu Discord nie powiodło się: {StatusCode}", userResponse.StatusCode);
			return ApiFailure(userResponse.StatusCode);
		}

		var discordUser = await userResponse.Content.ReadFromJsonAsync<DiscordUserResponse>(cancellationToken: cancellationToken);

		if (discordUser is null)
		{
			return AuthErrors.DiscordExchangeFailed;
		}

		if (!string.IsNullOrWhiteSpace(options.RequiredGuildId))
		{
			// Needs the "guilds" OAuth scope, requested alongside "identify" (see AuthEndpoints).
			using var guildsResponse = await GetAsync("https://discord.com/api/users/@me/guilds", token.AccessToken, cancellationToken);

			if (!guildsResponse.IsSuccessStatusCode)
			{
				logger.LogWarning("Pobranie listy serwerów Discord nie powiodło się: {StatusCode}", guildsResponse.StatusCode);
				return ApiFailure(guildsResponse.StatusCode);
			}

			var guilds = await guildsResponse.Content.ReadFromJsonAsync<List<DiscordGuildResponse>>(cancellationToken: cancellationToken);

			if (guilds?.Any(g => g.Id == options.RequiredGuildId) != true)
			{
				logger.LogWarning("Odrzucono logowanie Discord {DiscordId} — brak członkostwa w wymaganym serwerze", discordUser.Id);
				return AuthErrors.DiscordNotMember;
			}
		}

		var displayName = string.IsNullOrWhiteSpace(discordUser.GlobalName) ? discordUser.Username : discordUser.GlobalName;
		var avatarUrl = discordUser.Avatar is null
			? null
			: $"https://cdn.discordapp.com/avatars/{discordUser.Id}/{discordUser.Avatar}.png";

		return new DiscordProfile(discordUser.Id, displayName, avatarUrl);
	}

	/// <summary>Tells a broken configuration (client secret, redirect address) apart from a used or expired code.</summary>
	private async Task<Error> TokenFailureAsync(HttpResponseMessage response, CancellationToken cancellationToken)
	{
		if (IsTemporary(response.StatusCode))
		{
			logger.LogWarning("Wymiana kodu Discord OAuth nie powiodła się: {StatusCode}", response.StatusCode);
			return AuthErrors.DiscordUnavailable;
		}

		var failure = await response.Content.ReadFromJsonAsync<DiscordErrorResponse>(cancellationToken: cancellationToken);
		// Only the two OAuth error fields are logged: they carry no code, token or secret.
		logger.LogWarning("Wymiana kodu Discord OAuth nie powiodła się: {StatusCode} {Error} {Description}",
			response.StatusCode, failure?.Error, failure?.Description);

		var misconfigured = response.StatusCode == HttpStatusCode.Unauthorized
			|| failure?.Error is "invalid_client" or "unauthorized_client" or "unsupported_grant_type" or "invalid_scope"
			|| failure?.Description?.Contains("redirect_uri", StringComparison.Ordinal) == true;

		return misconfigured ? AuthErrors.DiscordMisconfigured : AuthErrors.DiscordExchangeFailed;
	}

	private async Task<HttpResponseMessage> GetAsync(string url, string accessToken, CancellationToken cancellationToken)
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

		return await httpClient.SendAsync(request, cancellationToken);
	}

	private static Error ApiFailure(HttpStatusCode status) =>
		IsTemporary(status) ? AuthErrors.DiscordUnavailable : AuthErrors.DiscordExchangeFailed;

	private static bool IsTemporary(HttpStatusCode status) =>
		status == HttpStatusCode.TooManyRequests || (int)status >= 500;

	#endregion

	#region Private Types

	private record DiscordTokenResponse([property: JsonPropertyName("access_token")] string AccessToken);

	private record DiscordUserResponse(
		[property: JsonPropertyName("id")] string Id,
		[property: JsonPropertyName("username")] string Username,
		[property: JsonPropertyName("global_name")] string? GlobalName,
		[property: JsonPropertyName("avatar")] string? Avatar);

	private record DiscordGuildResponse([property: JsonPropertyName("id")] string Id);

	private record DiscordErrorResponse(
		[property: JsonPropertyName("error")] string? Error,
		[property: JsonPropertyName("error_description")] string? Description);

	#endregion
}
