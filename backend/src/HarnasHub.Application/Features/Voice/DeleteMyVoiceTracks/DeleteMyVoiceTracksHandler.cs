using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.DeleteMyVoiceTracks;

/// <summary>Handles <see cref="DeleteMyVoiceTracksCommand"/>.</summary>
public class DeleteMyVoiceTracksHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IFileStorage fileStorage,
	IStorageOwnership storageOwnership,
	IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<DeleteMyVoiceTracksCommand, ErrorOr<DeletedVoiceTracksDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<DeletedVoiceTracksDto>> Handle(
		DeleteMyVoiceTracksCommand request, CancellationToken cancellationToken)
	{
		var discordId = await dbContext.Users.AsNoTracking()
			.Where(u => u.Id == currentUser.UserId)
			.Select(u => u.DiscordId)
			.FirstOrDefaultAsync(cancellationToken);
		var tracks = string.IsNullOrEmpty(discordId)
			? []
			: await dbContext.VoiceTracks
				.Where(t => dbContext.VoiceSpeakers.Any(s => s.Id == t.SpeakerId && s.DiscordId == discordId))
				.ToListAsync(cancellationToken);
		if (tracks.Count == 0)
		{
			return new DeletedVoiceTracksDto(0);
		}

		var recordingIds = tracks.Select(t => t.RecordingId).ToList();
		var recordings = await dbContext.VoiceRecordings.AsNoTracking()
			.Where(r => recordingIds.Contains(r.Id))
			.ToListAsync(cancellationToken);
		if (recordings.Any(VoiceRecordingMapping.IsBusy))
		{
			return VoiceErrors.StillRecording;
		}

		var deletion = await VoiceFiles.DeleteAsync(fileStorage, storageOwnership, tracks, cancellationToken);
		if (deletion.IsError)
		{
			return deletion.Errors;
		}

		dbContext.VoiceTracks.RemoveRange(tracks);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return new DeletedVoiceTracksDto(tracks.Count);
	}

	#endregion
}
