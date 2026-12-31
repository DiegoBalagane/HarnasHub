using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.DeleteVoiceTrack;

/// <summary>Handles <see cref="DeleteVoiceTrackCommand"/>. Ownership follows the Discord account the voice came from,
/// not the name somebody chose for it.</summary>
public class DeleteVoiceTrackHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IFileStorage fileStorage,
	IStorageOwnership storageOwnership,
	IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<DeleteVoiceTrackCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(DeleteVoiceTrackCommand request, CancellationToken cancellationToken)
	{
		var track = await dbContext.VoiceTracks.FirstOrDefaultAsync(t => t.Id == request.TrackId, cancellationToken);
		if (track is null)
		{
			return VoiceErrors.TrackNotFound;
		}

		if (!currentUser.IsVoiceStaff() && !await IsMineAsync(track.SpeakerId, cancellationToken))
		{
			return VoiceErrors.NotYourTrack;
		}

		var recording = await dbContext.VoiceRecordings.AsNoTracking()
			.FirstOrDefaultAsync(r => r.Id == track.RecordingId, cancellationToken);
		if (recording is not null && VoiceRecordingMapping.IsBusy(recording))
		{
			return VoiceErrors.StillRecording;
		}

		var deletion = await VoiceFiles.DeleteAsync(fileStorage, storageOwnership, [track], cancellationToken);
		if (deletion.IsError)
		{
			return deletion.Errors;
		}

		dbContext.VoiceTracks.Remove(track);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return Result.Success;
	}

	#endregion

	#region Private Methods

	private Task<bool> IsMineAsync(Guid speakerId, CancellationToken cancellationToken) =>
		dbContext.VoiceSpeakers.AnyAsync(
			s => s.Id == speakerId
				&& dbContext.Users.Any(u => u.Id == currentUser.UserId && u.DiscordId == s.DiscordId),
			cancellationToken);

	#endregion
}
