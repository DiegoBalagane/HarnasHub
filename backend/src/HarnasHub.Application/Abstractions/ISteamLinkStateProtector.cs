namespace HarnasHub.Application.Abstractions;

/// <summary>Creates and reads the signed, expiring state that ties a Steam sign-in to the user who started it.</summary>
public interface ISteamLinkStateProtector
{
	/// <summary>A new state for <paramref name="userId"/> with the values the one-time attempt row stores.</summary>
	SteamLinkState Create(Guid userId);

	/// <summary>The nonce hash of a state signed for <paramref name="userId"/> and not yet expired; otherwise null.</summary>
	string? ReadNonceHash(string state, Guid userId);
}

/// <summary>A freshly issued state and what to remember about it.</summary>
public record SteamLinkState(string State, string NonceHash, DateTime ExpiresAtUtc);
