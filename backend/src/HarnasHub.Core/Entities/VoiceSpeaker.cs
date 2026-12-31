namespace HarnasHub.Core.Entities;

/// <summary>A person heard on a recorded channel, with or without an account.</summary>
public class VoiceSpeaker
{
	#region Public Properties

	public Guid Id { get; set; }
	public string DiscordId { get; set; } = string.Empty;
	/// <summary>Name on Discord, refreshed on every contact.</summary>
	public string DiscordName { get; set; } = string.Empty;
	/// <summary>Name typed in by the staff for somebody without an account.</summary>
	public string? Alias { get; set; }
	/// <summary>The staff's "always" choice; null means matching an account by <see cref="DiscordId"/>.</summary>
	public Guid? UserId { get; set; }

	#endregion
}
