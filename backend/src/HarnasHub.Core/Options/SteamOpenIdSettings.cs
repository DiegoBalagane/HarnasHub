namespace HarnasHub.Core.Options;

/// <summary>"Connect Steam" (Steam OpenID 2.0) addresses; an empty <see cref="ReturnUrl"/> leaves linking switched off.</summary>
public class SteamOpenIdSettings
{
	public const string SectionName = "SteamOpenId";

	/// <summary>Path of the anonymous callback Steam sends the browser back to.</summary>
	public const string CallbackPath = "/api/steam/link/callback";

	/// <summary>Absolute address of the callback on this deployment; the OpenID realm is derived from its origin.</summary>
	public string ReturnUrl { get; set; } = string.Empty;

	/// <summary>Origin of the web app the callback redirects to; empty means the same origin as the API.</summary>
	public string FrontendUrl { get; set; } = string.Empty;

	/// <summary>Stops the application start on a malformed address; <paramref name="allowHttp"/> is for local development only.</summary>
	public void Validate(bool allowHttp)
	{
		if (!string.IsNullOrEmpty(ReturnUrl) && !IsPlainAddress(ReturnUrl, allowHttp, CallbackPath))
		{
			throw new InvalidOperationException(
				$"Konfiguracja 'SteamOpenId:ReturnUrl' musi być pełnym adresem {(allowHttp ? "http(s)" : "https")} " +
				$"zakończonym na '{CallbackPath}', bez parametrów i fragmentu.");
		}

		if (!string.IsNullOrEmpty(FrontendUrl) && !IsPlainAddress(FrontendUrl, allowHttp, path: null))
		{
			throw new InvalidOperationException(
				"Konfiguracja 'SteamOpenId:FrontendUrl' musi być pełnym adresem aplikacji bez parametrów i fragmentu (lub pusta).");
		}
	}

	private static bool IsPlainAddress(string value, bool allowHttp, string? path) =>
		Uri.TryCreate(value, UriKind.Absolute, out var uri)
		&& (uri.Scheme == Uri.UriSchemeHttps || (allowHttp && uri.Scheme == Uri.UriSchemeHttp))
		&& !value.Contains('?') && !value.Contains('#')
		&& uri.UserInfo.Length == 0
		&& (path is null || uri.AbsolutePath == path);
}
