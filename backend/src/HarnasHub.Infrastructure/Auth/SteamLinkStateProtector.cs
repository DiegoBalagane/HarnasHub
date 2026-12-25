#region Usings

using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Auth;

/// <summary>
/// HMAC-signed state <c>nonce[32] | expiry[8] | mac[32]</c> (base64url). The user id is signed but not carried, so Steam never
/// sees it. The key is derived from <c>Jwt:Secret</c>, and the value is deliberately not a JWT so it can never pass as one.
/// </summary>
public class SteamLinkStateProtector(IOptions<JwtSettings> jwt, TimeProvider timeProvider) : ISteamLinkStateProtector
{
	#region Private Fields

	private const int NonceLength = 32;
	private const int ExpiryLength = 8;
	private const int MacLength = 32;
	private const int StateLength = NonceLength + ExpiryLength + MacLength;
	private const int EncodedLength = 96;
	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
	private static readonly byte[] KeyInfo = Encoding.UTF8.GetBytes("harnashub/steam-link-state/v1");
	private static readonly byte[] Purpose = Encoding.UTF8.GetBytes("steam-link-v1");

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public SteamLinkState Create(Guid userId)
	{
		var nonce = RandomNumberGenerator.GetBytes(NonceLength);
		var expiresAt = timeProvider.GetUtcNow().Add(Lifetime).ToUnixTimeSeconds();
		var state = new byte[StateLength];
		nonce.CopyTo(state, 0);
		BinaryPrimitives.WriteInt64BigEndian(state.AsSpan(NonceLength), expiresAt);
		Sign(userId, state.AsSpan(0, NonceLength + ExpiryLength)).CopyTo(state, NonceLength + ExpiryLength);

		return new SteamLinkState(
			Base64Url.EncodeToString(state),
			Hash(nonce),
			DateTimeOffset.FromUnixTimeSeconds(expiresAt).UtcDateTime);
	}

	/// <inheritdoc />
	public string? ReadNonceHash(string state, Guid userId)
	{
		if (state.Length != EncodedLength || !Base64Url.IsValid(state, out var decodedLength) || decodedLength != StateLength)
		{
			return null;
		}

		var bytes = Base64Url.DecodeFromChars(state);
		var expected = Sign(userId, bytes.AsSpan(0, NonceLength + ExpiryLength));

		if (!CryptographicOperations.FixedTimeEquals(expected, bytes.AsSpan(NonceLength + ExpiryLength)))
		{
			return null;
		}

		var expiresAt = BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(NonceLength));

		return timeProvider.GetUtcNow().ToUnixTimeSeconds() < expiresAt ? Hash(bytes.AsSpan(0, NonceLength)) : null;
	}

	#endregion

	#region Private Methods

	private byte[] Sign(Guid userId, ReadOnlySpan<byte> nonceAndExpiry)
	{
		var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(jwt.Value.Secret), MacLength, salt: null, info: KeyInfo);
		byte[] data = [.. Purpose, .. userId.ToByteArray(), .. nonceAndExpiry];

		return HMACSHA256.HashData(key, data);
	}

	private static string Hash(ReadOnlySpan<byte> nonce) => Convert.ToHexString(SHA256.HashData(nonce));

	#endregion
}
