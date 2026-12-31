using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceTrack;

/// <summary>Handles <see cref="UpdateVoiceTrackCommand"/>.</summary>
public class UpdateVoiceTrackHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UpdateVoiceTrackCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(UpdateVoiceTrackCommand request, CancellationToken cancellationToken)
	{
		var track = await dbContext.VoiceTracks.FirstOrDefaultAsync(t => t.Id == request.TrackId, cancellationToken);
		if (track is null)
		{
			return VoiceErrors.TrackNotFound;
		}

		var member = await VoiceAssignment.CheckMemberAsync(dbContext, request.UserId, cancellationToken);
		if (member.IsError)
		{
			return member.Errors;
		}

		track.UserId = request.UserId;
		track.Alias = VoiceAssignment.CleanAlias(request.Alias);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return Result.Success;
	}

	#endregion
}
