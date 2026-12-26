#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.KeyMoments;

/// <summary>Storage that serves everything except approval files, whose reads fail.</summary>
public class FailingApprovalStorage(TestFileStorage inner) : IFileStorage
{
	#region Public Properties

	/// <inheritdoc />
	public bool IsConfigured => inner.IsConfigured;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken) =>
		inner.ExistsAsync(objectKey, cancellationToken);

	/// <inheritdoc />
	public Task<Stream> OpenReadAsync(string objectKey, CancellationToken cancellationToken) =>
		objectKey.EndsWith("key-moments.json", StringComparison.Ordinal)
			? throw new IOException("unreachable")
			: inner.OpenReadAsync(objectKey, cancellationToken);

	/// <inheritdoc />
	public Task<PresignedUpload> CreatePresignedUploadAsync(string keyPrefix, long sizeBytes, TimeSpan expiry, CancellationToken cancellationToken) =>
		inner.CreatePresignedUploadAsync(keyPrefix, sizeBytes, expiry, cancellationToken);

	/// <inheritdoc />
	public Task<string> CreatePresignedDownloadUrlAsync(string objectKey, TimeSpan expiry, CancellationToken cancellationToken) =>
		inner.CreatePresignedDownloadUrlAsync(objectKey, expiry, cancellationToken);

	/// <inheritdoc />
	public Task DeleteAsync(string objectKey, CancellationToken cancellationToken) => inner.DeleteAsync(objectKey, cancellationToken);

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
