#region Usings

using System.Buffers.Binary;
using System.Security.Cryptography;
using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Infrastructure.Security;

/// <summary><see cref="IPlayerKeyProvider"/> using HMAC-SHA256 with a random secret kept in object storage. The secret
/// is created under <see cref="IPlayerKeyLock"/> and never overwritten.</summary>
public sealed class StoragePlayerKeyProvider(IFileStorage fileStorage, IPlayerKeyLock keyLock) : IPlayerKeyProvider
{
	#region Public Fields

	/// <summary>Object key of the secret; no cleanup sweep touches the <c>training/</c> prefix.</summary>
	public const string ObjectKey = "training/player-key";

	#endregion

	#region Private Fields

	private const int SecretBytes = 32;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<Func<long, long>?> GetHasherAsync(bool allowCreate, CancellationToken cancellationToken)
	{
		if (await fileStorage.ExistsAsync(ObjectKey, cancellationToken))
		{
			return Hasher(await ReadAsync(cancellationToken));
		}

		if (!allowCreate)
		{
			return null;
		}

		await using var held = await keyLock.AcquireAsync(cancellationToken);

		// Another instance may have created it while this one waited.
		if (await fileStorage.ExistsAsync(ObjectKey, cancellationToken))
		{
			return Hasher(await ReadAsync(cancellationToken));
		}

		var secret = RandomNumberGenerator.GetBytes(SecretBytes);
		using var content = new MemoryStream(secret);
		await fileStorage.UploadAsync(ObjectKey, content, "application/octet-stream", cancellationToken);
		return Hasher(secret);
	}

	#endregion

	#region Private Methods

	// Positive and never 0 (the bots' SteamID), so it fits wherever a SteamID64 does.
	private static Func<long, long> Hasher(byte[] secret) => steamId64 =>
	{
		Span<byte> input = stackalloc byte[sizeof(long)];
		BinaryPrimitives.WriteInt64LittleEndian(input, steamId64);
		var hash = HMACSHA256.HashData(secret, input);
		return Math.Max(1, BinaryPrimitives.ReadInt64LittleEndian(hash) & long.MaxValue);
	};

	private async Task<byte[]> ReadAsync(CancellationToken cancellationToken)
	{
		await using var stream = await fileStorage.OpenReadAsync(ObjectKey, cancellationToken);
		using var buffer = new MemoryStream();
		await stream.CopyToAsync(buffer, cancellationToken);

		return buffer.Length == SecretBytes
			? buffer.ToArray()
			: throw new InvalidDataException("Klucz graczy w magazynie plików ma zły rozmiar.");
	}

	#endregion
}
