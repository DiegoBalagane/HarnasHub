namespace HarnasHub.Application.Common;

/// <summary>Which link schemes users may save: saved links end up in an <c>href</c>, so <c>javascript:</c> and the like are refused.</summary>
public static class LinkRules
{
	#region Public Methods

	/// <summary>Whether <paramref name="url"/> is an absolute http or https address.</summary>
	public static bool IsWebLink(string? url) => HasScheme(url, Uri.UriSchemeHttp, Uri.UriSchemeHttps);

	/// <summary>Like <see cref="IsWebLink"/>, plus <c>steam://</c>: a calendar event may carry a server "connect" link.</summary>
	public static bool IsEventLink(string? url) => HasScheme(url, Uri.UriSchemeHttp, Uri.UriSchemeHttps, "steam");

	#endregion

	#region Private Methods

	private static bool HasScheme(string? url, params string[] schemes) =>
		Uri.IsWellFormedUriString(url, UriKind.Absolute)
		&& Uri.TryCreate(url, UriKind.Absolute, out var uri)
		&& schemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase);

	#endregion
}
