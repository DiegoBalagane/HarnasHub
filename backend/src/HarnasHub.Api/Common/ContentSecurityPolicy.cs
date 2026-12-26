namespace HarnasHub.Api.Common;

/// <summary>The Content-Security-Policy of the app. It lists the only origins the SPA uses: YouTube embeds, Discord
/// avatars and the object store (presigned uploads, board backgrounds, grenade videos). A new external resource has to
/// be added here or the browser blocks it.</summary>
public static class ContentSecurityPolicy
{
	#region Public Methods

	/// <summary>Builds the header value for the configured object store endpoint (empty when there is none).</summary>
	public static string Build(string? s3Endpoint)
	{
		var s3Origin = Uri.TryCreate(s3Endpoint, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : null;

		return string.Join("; ",
			"default-src 'self'",
			"script-src 'self'",
			"style-src 'self' 'unsafe-inline'",
			$"img-src 'self' data: blob: https://cdn.discordapp.com https://img.youtube.com {s3Origin}".TrimEnd(),
			// blob: lets the chosen file be previewed before it is compressed and sent.
			$"media-src 'self' blob: {s3Origin}".TrimEnd(),
			"font-src 'self' data:",
			$"connect-src 'self' {s3Origin}".TrimEnd(),
			"frame-src https://www.youtube-nocookie.com https://www.youtube.com",
			"worker-src 'self'",
			"manifest-src 'self'",
			"object-src 'none'",
			"base-uri 'self'",
			"form-action 'self'",
			"frame-ancestors 'none'");
	}

	#endregion
}
