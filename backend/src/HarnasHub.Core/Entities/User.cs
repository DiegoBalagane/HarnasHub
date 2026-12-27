using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>A team member account — player, coach, or manager. Identity comes from Discord OAuth, no local password.</summary>
public class User
{
	#region Public Properties

	public Guid Id { get; set; }
	public string DiscordId { get; set; } = string.Empty;
	public string DisplayName { get; set; } = string.Empty;
	public string? AvatarUrl { get; set; }
	public AccessLevel AccessLevel { get; set; }
	public bool IsCoach { get; set; }
	/// <summary>Whether the coach tag grants anything right now: never for a Guest, who has no access to team data.</summary>
	public bool IsActiveCoach => IsCoach && AccessLevel != AccessLevel.Guest;
	public TeamRole? TeamRole { get; set; }
	public RosterSlot? RosterSlot { get; set; }
	public PinColor? PinColor { get; set; }
	public string? PinMark { get; set; }
	public string? InGameNickname { get; set; }
	/// <summary>SteamID64 of the linked Steam account (unique), used to match this player to a CS2 demo's participants.
	/// A string, not a number — like <see cref="DiscordId"/>, it exceeds Number.MAX_SAFE_INTEGER and would lose precision in JS/JSON.</summary>
	public string? SteamId64 { get; set; }
	/// <summary>When Steam itself confirmed <see cref="SteamId64"/>; null for a manual or older, unconfirmed value.</summary>
	public DateTime? SteamLinkedAtUtc { get; set; }
	/// <summary>Steam-confirmed SteamID64s this account used before, so deleting the account also removes data stored under them.</summary>
	public List<string> PreviousSteamIds { get; set; } = [];
	/// <summary>Whether the player appears in team stats (leaderboard, opponent report "our" side, dashboard rankings); hiding never deletes data.</summary>
	public bool ShowInStats { get; set; } = true;
	/// <summary>Whether the player appears in the availability calendar, daily status lists and their counts; hiding never deletes data.</summary>
	public bool ShowInCalendar { get; set; } = true;
	/// <summary>Manually set FACEIT nickname for players whose SteamID64 is not linked to FACEIT (or who have none); used as a fallback lookup.</summary>
	public string? FaceitNickname { get; set; }
	public DateTime CreatedAtUtc { get; set; }
	/// <summary>Raised by "sign out everywhere": tokens issued with an older value are no longer accepted.</summary>
	public int SessionVersion { get; set; }

	/// <summary>Raised to kill the member's calendar subscription link without signing them out.</summary>
	public int CalendarFeedVersion { get; set; }

	#endregion

	#region Public Methods

	/// <summary>The only way to change the Steam link: remembers a replaced Steam-confirmed id and sets the confirmation date.
	/// A manual value is remembered only with <paramref name="rememberUnconfirmed"/>: it may be a typo pointing at
	/// somebody else, whose data must survive this account.</summary>
	public void ChangeSteamId(string? steamId64, DateTime? linkedAtUtc, bool rememberUnconfirmed = false)
	{
		if ((SteamLinkedAtUtc is not null || rememberUnconfirmed) && SteamId64 is { Length: > 0 } previous && previous != steamId64 && !PreviousSteamIds.Contains(previous))
		{
			PreviousSteamIds = [.. PreviousSteamIds, previous];
		}

		SteamId64 = steamId64;
		SteamLinkedAtUtc = linkedAtUtc;
	}

	#endregion
}
