#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Auth;

/// <summary>Stateless-mode Steam OpenID 2.0 client; every request goes to the fixed Steam endpoint.</summary>
public class SteamOpenIdClient(
	HttpClient httpClient,
	IOptions<SteamOpenIdSettings> settings,
	TimeProvider timeProvider,
	ILogger<SteamOpenIdClient> logger)
	: ISteamOpenIdClient
{
	#region Private Fields

	private const string IdentifierSelect = "http://specs.openid.net/auth/2.0/identifier_select";

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public bool IsConfigured => !string.IsNullOrEmpty(settings.Value.ReturnUrl);

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public string BuildAuthorizationUrl(string state)
	{
		var realm = new Uri(settings.Value.ReturnUrl).GetLeftPart(UriPartial.Authority) + "/";
		var query = new Dictionary<string, string>
		{
			["openid.ns"] = SteamOpenIdAssertionValidator.Namespace,
			["openid.mode"] = "checkid_setup",
			["openid.claimed_id"] = IdentifierSelect,
			["openid.identity"] = IdentifierSelect,
			["openid.return_to"] = ReturnTo(state),
			["openid.realm"] = realm,
		};

		return SteamOpenIdAssertionValidator.Endpoint + "?"
			+ string.Join("&", query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
	}

	/// <inheritdoc />
	public string? ValidateAssertion(IReadOnlyDictionary<string, string> parameters, string state) =>
		IsConfigured
			? SteamOpenIdAssertionValidator.Validate(parameters, ReturnTo(state), timeProvider.GetUtcNow())
			: null;

	/// <inheritdoc />
	public async Task<SteamVerification> ConfirmAsync(
		IReadOnlyDictionary<string, string> parameters,
		CancellationToken cancellationToken)
	{
		var form = new Dictionary<string, string>(parameters) { ["openid.mode"] = "check_authentication" };

		try
		{
			// No retry: Steam confirms an assertion only once.
			using var response = await httpClient.PostAsync(
				SteamOpenIdAssertionValidator.Endpoint, new FormUrlEncodedContent(form), cancellationToken);

			if ((int)response.StatusCode >= 500 || response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
			{
				logger.LogWarning("Steam nie odpowiedział na weryfikację: {StatusCode}", response.StatusCode);
				return SteamVerification.Unavailable;
			}

			if (response.StatusCode != System.Net.HttpStatusCode.OK)
			{
				return SteamVerification.Rejected;
			}

			var lines = (await response.Content.ReadAsStringAsync(cancellationToken)).Split('\n');

			return lines.Contains("is_valid:true") && lines.Contains($"ns:{SteamOpenIdAssertionValidator.Namespace}")
				? SteamVerification.Confirmed
				: SteamVerification.Rejected;
		}
		catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
			&& !cancellationToken.IsCancellationRequested)
		{
			logger.LogWarning(exception, "Nie udało się połączyć ze Steam");
			return SteamVerification.Unavailable;
		}
	}

	#endregion

	#region Private Methods

	private string ReturnTo(string state) => $"{settings.Value.ReturnUrl}?state={state}";

	#endregion
}
