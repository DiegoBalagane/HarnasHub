using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Core.Entities;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>Removes stored voice. Rows may go only after this succeeded, so that no file is left without an owner.</summary>
public static class VoiceFiles
{
	#region Public Methods

	/// <summary>Deletes everything stored for <paramref name="tracks"/>, or nothing when the bucket is not provably this
	/// environment's own. A failing store throws.</summary>
	public static async Task<ErrorOr<Success>> DeleteAsync(
		IFileStorage storage, IStorageOwnership ownership, IReadOnlyCollection<VoiceTrack> tracks, CancellationToken cancellationToken)
	{
		if (tracks.Count == 0)
		{
			return Result.Success;
		}

		if (await ownership.CheckAsync(cancellationToken) != StorageOwnershipState.Owned)
		{
			return VoiceErrors.DeletionBlocked;
		}

		foreach (var track in tracks)
		{
			await DeletePrefixAsync(storage, StorageKeys.VoiceTrackPrefix(track.RecordingId, track.Id), cancellationToken);
		}

		return Result.Success;
	}

	/// <summary>Deletes every object under <paramref name="prefix"/>; the caller has checked who owns the bucket.</summary>
	public static Task<int> DeletePrefixAsync(IFileStorage storage, string prefix, CancellationToken cancellationToken) =>
		storage.DeleteOlderThanAsync(prefix, DateTime.MaxValue, cancellationToken);

	#endregion
}
