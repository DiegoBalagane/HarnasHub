using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceRecording;

/// <summary>Handles <see cref="UpdateVoiceRecordingCommand"/>.</summary>
public class UpdateVoiceRecordingHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UpdateVoiceRecordingCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(UpdateVoiceRecordingCommand request, CancellationToken cancellationToken)
	{
		var recording = await dbContext.VoiceRecordings.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
		if (recording is null)
		{
			return VoiceErrors.RecordingNotFound;
		}

		if (request.LinkedMatchIds is { } requested)
		{
			var ids = requested.Distinct().ToList();
			// Only newly pinned matches must exist: an already pinned one may have been deleted since.
			var added = ids.Except(recording.LinkedMatchIds).ToList();
			if (await dbContext.MatchResults.CountAsync(m => added.Contains(m.Id), cancellationToken) != added.Count)
			{
				return VoiceErrors.UnknownMatch;
			}

			recording.LinkedMatchIds = ids;
		}

		recording.KeepForever = request.KeepForever ?? recording.KeepForever;
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return Result.Success;
	}

	#endregion
}
