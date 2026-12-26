#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.UploadNadeVideo;

/// <summary>Runs an action after the first upload, to interleave another change with a running request.</summary>
public class DeletingStorage(IFileStorage inner, Func<Task> afterFirstUpload) : IFileStorage
{
	#region Private Fields

	private bool _ran;

	#endregion

	#region Public Properties

	public bool IsConfigured => inner.IsConfigured;

	#endregion

	#region Public Methods

	public async Task UploadAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken)
	{
		await inner.UploadAsync(objectKey, content, contentType, cancellationToken);
		if (!_ran)
		{
			_ran = true;
			await afterFirstUpload();
		}
	}

	public Task DeleteAsync(string objectKey, CancellationToken cancellationToken) => inner.DeleteAsync(objectKey, cancellationToken);

	public Task<PresignedUpload> CreatePresignedUploadAsync(string keyPrefix, long sizeBytes, TimeSpan expiry, CancellationToken cancellationToken) =>
		inner.CreatePresignedUploadAsync(keyPrefix, sizeBytes, expiry, cancellationToken);

	public Task<string> CreatePresignedDownloadUrlAsync(string objectKey, TimeSpan expiry, CancellationToken cancellationToken) =>
		inner.CreatePresignedDownloadUrlAsync(objectKey, expiry, cancellationToken);

	public Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken) => inner.ExistsAsync(objectKey, cancellationToken);

	public Task<Stream> OpenReadAsync(string objectKey, CancellationToken cancellationToken) => inner.OpenReadAsync(objectKey, cancellationToken);

	public Task<IReadOnlyList<string>> ListKeysAsync(string keyPrefix, CancellationToken cancellationToken) =>
		inner.ListKeysAsync(keyPrefix, cancellationToken);

	public Task<int> DeleteOlderThanAsync(string keyPrefix, DateTime olderThanUtc, CancellationToken cancellationToken, IReadOnlySet<string>? keep = null) =>
		inner.DeleteOlderThanAsync(keyPrefix, olderThanUtc, cancellationToken, keep);

	#endregion
}
