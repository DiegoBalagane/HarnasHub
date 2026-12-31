#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.Storage;

/// <summary><see cref="IFileStorage"/> that leaves retained files in place while the bucket is not provably this
/// environment's own, e.g. when a copy of another environment's database deletes a match. Uploads waiting to be
/// processed are still removed: their random keys belong to whoever made them.</summary>
public sealed class OwnershipGuardedStorage(
	IFileStorage inner, IStorageOwnership ownership, ILogger<OwnershipGuardedStorage> logger) : IFileStorage
{
	#region Private Fields

	private static readonly string[] RetainedPrefixes =
		["matches/", "opponents/", "training/", $"{StorageKeys.BoardImagePrefix}/", $"{StorageKeys.NadeVideoPrefix}/",
			$"{StorageKeys.VoicePrefix}/"];

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public bool IsConfigured => inner.IsConfigured;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
	{
		if (RetainedPrefixes.Any(prefix => objectKey.StartsWith(prefix, StringComparison.Ordinal)))
		{
			var state = await ownership.CheckAsync(cancellationToken);
			if (state != StorageOwnershipState.Owned)
			{
				logger.LogWarning("Plik {ObjectKey} zostaje w magazynie: {Reason}", objectKey, state.Describe());
				return;
			}
		}

		await inner.DeleteAsync(objectKey, cancellationToken);
	}

	/// <inheritdoc />
	public Task<PresignedUpload> CreatePresignedUploadAsync(string keyPrefix, long sizeBytes, TimeSpan expiry, CancellationToken cancellationToken) =>
		inner.CreatePresignedUploadAsync(keyPrefix, sizeBytes, expiry, cancellationToken);

	/// <inheritdoc />
	public Task<string> CreatePresignedDownloadUrlAsync(string objectKey, TimeSpan expiry, CancellationToken cancellationToken) =>
		inner.CreatePresignedDownloadUrlAsync(objectKey, expiry, cancellationToken);

	/// <inheritdoc />
	public Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken) =>
		inner.ExistsAsync(objectKey, cancellationToken);

	/// <inheritdoc />
	public Task<Stream> OpenReadAsync(string objectKey, CancellationToken cancellationToken) =>
		inner.OpenReadAsync(objectKey, cancellationToken);

	/// <inheritdoc />
	public Task UploadAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken) =>
		inner.UploadAsync(objectKey, content, contentType, cancellationToken);

	/// <inheritdoc />
	public Task<IReadOnlyList<string>> ListKeysAsync(string keyPrefix, CancellationToken cancellationToken) =>
		inner.ListKeysAsync(keyPrefix, cancellationToken);

	/// <inheritdoc />
	public Task<int> DeleteOlderThanAsync(string keyPrefix, DateTime olderThanUtc, CancellationToken cancellationToken, IReadOnlySet<string>? keep = null) =>
		inner.DeleteOlderThanAsync(keyPrefix, olderThanUtc, cancellationToken, keep);

	#endregion
}
