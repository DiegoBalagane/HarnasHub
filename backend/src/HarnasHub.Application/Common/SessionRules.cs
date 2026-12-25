namespace HarnasHub.Application.Common;

/// <summary>How long a signed-in session may be extended, and the token claims that carry what is needed to enforce it.</summary>
public static class SessionRules
{
	#region Public Fields

	/// <summary>Claim with the account's session version at the time the token was issued; a token without it counts as 0.</summary>
	public const string VersionClaim = "session_version";

	/// <summary>Claim with the Unix time of the sign-in the session started with, carried over by every refresh.</summary>
	public const string StartedAtClaim = "session_start";

	/// <summary>Longest a session lives, however often it is refreshed; after that the user signs in with Discord again.</summary>
	public static readonly TimeSpan MaxLifetime = TimeSpan.FromDays(90);

	#endregion
}
