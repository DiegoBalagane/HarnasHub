using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.DeleteVoiceRecording;

/// <summary>Handles <see cref="DeleteVoiceRecordingCommand"/>: files first, then rows.</summary>
public class DeleteVoiceRecordingHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IStorageOwnership storageOwnership,
	IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<DeleteVoiceRecordingCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(DeleteVoiceRecordingCommand request, CancellationToken cancellationToken)
	{
		var recording = await dbContext.VoiceRecordings.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
		if (recording is null)
		{
			return VoiceErrors.RecordingNotFound;
		}

		if (VoiceRecordingMapping.IsBusy(recording))
		{
			return VoiceErrors.StillRecording;
		}

		var tracks = await dbContext.VoiceTracks.Where(t => t.RecordingId == recording.Id).ToListAsync(cancellationToken);
		var deletion = await VoiceFiles.DeleteAsync(fileStorage, storageOwnership, tracks, cancellationToken);
		if (deletion.IsError)
		{
			return deletion.Errors;
		}

		dbContext.VoiceTracks.RemoveRange(tracks);
		dbContext.VoiceRecordings.Remove(recording);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return Result.Success;
	}

	#endregion
}
