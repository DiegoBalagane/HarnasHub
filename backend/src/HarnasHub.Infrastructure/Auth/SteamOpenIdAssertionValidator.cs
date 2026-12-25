#region Usings

using System.Globalization;
using System.Text.RegularExpressions;
using HarnasHub.Application.Features.Roster.Shared;

#endregion

namespace HarnasHub.Infrastructure.Auth;

/// <summary>
/// Local checks of a Steam OpenID 2.0 positive assertion (spec §10.1, §11). Instead of discovery on the claimed id (§11.2)
/// only Steam's own host and its one known endpoint are accepted, so no address from the client is ever fetched.
/// </summary>
public static partial class SteamOpenIdAssertionValidator
{
	#region Public Fields

	/// <summary>Steam's only OpenID endpoint.</summary>
	public const string Endpoint = "https://steamcommunity.com/openid/login";

	/// <summary>The OpenID 2.0 namespace.</summary>
	public const string Namespace = "http://specs.openid.net/auth/2.0";

	#endregion

	#region Private Fields

	private const int MaxNonceLength = 255;
	private const string NonceTimeFormat = "yyyy-MM-ddTHH:mm:ss'Z'";
	private const int NonceTimeLength = 20;
	private static readonly TimeSpan MaxNonceAge = TimeSpan.FromMinutes(10);
	private static readonly TimeSpan MaxClockSkew = TimeSpan.FromMinutes(5);
	private static readonly string[] RequiredSignedFields =
		["op_endpoint", "claimed_id", "identity", "return_to", "response_nonce", "assoc_handle"];

	#endregion

	#region Public Methods

	/// <summary>The asserted SteamID64 when every field passes against <paramref name="expectedReturnTo"/>; otherwise null.</summary>
	public static string? Validate(IReadOnlyDictionary<string, string> parameters, string expectedReturnTo, DateTimeOffset now)
	{
		string Field(string name) => parameters.GetValueOrDefault($"openid.{name}") ?? string.Empty;

		if (Field("mode") != "id_res"
			|| Field("ns") != Namespace
			|| Field("op_endpoint") != Endpoint
			|| Field("return_to") != expectedReturnTo)
		{
			return null;
		}

		var claimedId = ClaimedIdPattern().Match(Field("claimed_id"));

		if (!claimedId.Success || Field("identity") != claimedId.Value || !SteamId64Format.IsValid(claimedId.Groups[1].Value))
		{
			return null;
		}

		var signed = Field("signed").Split(',');

		if (RequiredSignedFields.Except(signed, StringComparer.Ordinal).Any() || Field("sig").Length == 0)
		{
			return null;
		}

		return IsNonceFresh(Field("response_nonce"), now) ? claimedId.Groups[1].Value : null;
	}

	#endregion

	#region Private Methods

	private static bool IsNonceFresh(string nonce, DateTimeOffset now) =>
		nonce.Length is >= NonceTimeLength and <= MaxNonceLength
		&& DateTimeOffset.TryParseExact(
			nonce[..NonceTimeLength], NonceTimeFormat, CultureInfo.InvariantCulture,
			DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var issuedAt)
		&& now - issuedAt <= MaxNonceAge
		&& issuedAt - now <= MaxClockSkew;

	// \z and [0-9] on purpose: in .NET "$" lets a trailing newline through and "\d" matches non-ASCII digits.
	[GeneratedRegex(@"\Ahttps://steamcommunity\.com/openid/id/([0-9]{17})\z", RegexOptions.CultureInvariant)]
	private static partial Regex ClaimedIdPattern();

	#endregion
}
