namespace HarnasHub.Core.Entities;

/// <summary>A pending "Connect Steam" attempt; at most one per user and consumed exactly once.</summary>
public class SteamLinkAttempt
{
	#region Public Properties

	public Guid Id { get; set; }
	public Guid UserId { get; set; }
	/// <summary>SHA-256 (hex) of the random nonce inside the signed state; the nonce itself is never stored.</summary>
	public string NonceHash { get; set; } = string.Empty;
	public DateTime ExpiresAtUtc { get; set; }

	#endregion
}
