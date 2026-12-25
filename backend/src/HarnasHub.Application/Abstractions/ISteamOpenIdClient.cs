namespace HarnasHub.Application.Abstractions;

/// <summary>Steam OpenID 2.0: builds the sign-in address, checks the returned fields and confirms them with Steam.</summary>
public interface ISteamOpenIdClient
{
	/// <summary>False when no return address is configured, so linking cannot start.</summary>
	bool IsConfigured { get; }

	/// <summary>The Steam address the browser is sent to, carrying <paramref name="state"/> back in <c>return_to</c>.</summary>
	string BuildAuthorizationUrl(string state);

	/// <summary>Checks every <c>openid.*</c> field locally; returns the asserted SteamID64, or null when any check fails.</summary>
	string? ValidateAssertion(IReadOnlyDictionary<string, string> parameters, string state);

	/// <summary>Asks Steam (<c>check_authentication</c>) whether it really issued these fields; Steam answers only once per assertion.</summary>
	Task<SteamVerification> ConfirmAsync(IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken);
}

/// <summary>Outcome of asking Steam to confirm an assertion.</summary>
public enum SteamVerification
{
	Confirmed,
	Rejected,
	Unavailable
}
