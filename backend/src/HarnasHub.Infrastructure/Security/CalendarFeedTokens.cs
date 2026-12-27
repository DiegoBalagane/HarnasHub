#region Usings

using System.Security.Cryptography;
using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Security;

/// <summary>HMAC-SHA256 over the member id, session version and feed version, keyed by a key derived from the JWT secret for this
/// purpose only, so a feed token can never be confused with a session.</summary>
public class CalendarFeedTokens(IOptions<JwtSettings> settings) : ICalendarFeedTokens
{
	#region Private Fields

	private const string KeyPurpose = "harnashub:calendar-feed:v1";

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public string Create(Guid userId, int sessionVersion, int feedVersion)
	{
		var key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(settings.Value.Secret), Encoding.UTF8.GetBytes(KeyPurpose));
		var mac = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{userId:N}:{sessionVersion}:{feedVersion}"));
		return Convert.ToHexStringLower(mac);
	}

	/// <inheritdoc />
	public bool IsValid(Guid userId, int sessionVersion, int feedVersion, string token) =>
		CryptographicOperations.FixedTimeEquals(
			Encoding.UTF8.GetBytes(Create(userId, sessionVersion, feedVersion)),
			Encoding.UTF8.GetBytes(token));

	#endregion
}
