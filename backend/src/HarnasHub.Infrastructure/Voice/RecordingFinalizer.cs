#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Turns the stored segments of a finished recording into one file per person. May be repeated at any point: a
/// segment is removed only after its file is stored and registered.</summary>
internal sealed class RecordingFinalizer(IFileStorage storage, IStorageOwnership ownership, IServiceScopeFactory scopeFactory)
{
	#region Private Fields

	private const string ContentType = "audio/ogg";

	#endregion

	#region Public Methods

	/// <summary>Puts every unfinished track together, one at a time, and marks the recording as ready.</summary>
	public async Task FinalizeAsync(Guid recordingId, CancellationToken cancellationToken)
	{
		await using var scope = scopeFactory.CreateAsyncScope();
		var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		if (await db.VoiceRecordings.FirstOrDefaultAsync(r => r.Id == recordingId, cancellationToken) is not { } recording)
		{
			return;
		}

		var tracks = await db.VoiceTracks.Where(track => track.RecordingId == recordingId).ToListAsync(cancellationToken);
		var length = (recording.EndedAtUtc ?? recording.StartedAtUtc) - recording.StartedAtUtc;

		foreach (var track in tracks.Where(track => track.ObjectKey is null).ToList())
		{
			if (!await AssembleAsync(track, length, cancellationToken))
			{
				// The process stopped before anything of this person was stored.
				db.VoiceTracks.Remove(track);
				tracks.Remove(track);
			}

			await db.SaveChangesAsync(cancellationToken);
		}

		// Segments of a copied database may belong to another environment, which still needs them.
		if (tracks.Count > 0 && await ownership.CheckAsync(cancellationToken) == StorageOwnershipState.Owned)
		{
			foreach (var track in tracks)
			{
				await VoiceFiles.DeletePrefixAsync(storage, StorageKeys.VoiceSegmentPrefix(recordingId, track.Id), cancellationToken);
			}
		}

		// A crash can leave more sound stored than the last saved progress says.
		var longest = TimeSpan.FromMilliseconds(tracks.Select(track => track.DurationMs).DefaultIfEmpty().Max());
		if (longest - length > TimeSpan.FromSeconds(1))
		{
			recording.EndedAtUtc = recording.StartedAtUtc + longest;
		}

		recording.HasQualityIssues |= RecordingRules.IsLossy(tracks.Sum(track => track.Packets), tracks.Sum(track => track.LostPackets));
		if (recording.Status == VoiceRecordingStatus.Finalizing)
		{
			recording.Status = VoiceRecordingStatus.Ready;
		}

		await db.SaveChangesAsync(cancellationToken);
	}

	#endregion

	#region Private Methods

	/// <summary>Joins the segments in a temporary file, since hours of sound must not sit in memory. False when there are none.</summary>
	private async Task<bool> AssembleAsync(VoiceTrack track, TimeSpan length, CancellationToken cancellationToken)
	{
		var keys = await storage.ListKeysAsync(StorageKeys.VoiceSegmentPrefix(track.RecordingId, track.Id), cancellationToken);
		if (keys.Count == 0)
		{
			return false;
		}

		await using var file = new FileStream(
			Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
			81920, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
		foreach (var key in keys.Order(StringComparer.Ordinal))
		{
			await using var segment = await storage.OpenReadAsync(key, cancellationToken);
			await segment.CopyToAsync(file, cancellationToken);
		}

		file.Position = 0;
		var scan = await OggOpusScan.ReadAsync(file, cancellationToken);
		var end = scan.LastPage.Granule;
		if (!scan.IsFinished)
		{
			var writer = OggOpusWriter.Resume(file, scan.LastPage);
			writer.FillTo(RecordingClock.ToSamples(length));
			writer.Finish();
			end = writer.Position;
		}

		file.Position = 0;
		var objectKey = StorageKeys.VoiceTrack(track.RecordingId, track.Id);
		await storage.UploadAsync(objectKey, file, ContentType, cancellationToken);
		track.ObjectKey = objectKey;
		track.SizeBytes = file.Length;
		track.DurationMs = OggOpusScan.ToMs(end);
		track.Speech = [.. scan.SpeechMs];

		return true;
	}

	#endregion
}
