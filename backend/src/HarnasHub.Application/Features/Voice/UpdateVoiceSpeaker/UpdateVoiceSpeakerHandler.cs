using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceSpeaker;

/// <summary>Handles <see cref="UpdateVoiceSpeakerCommand"/>.</summary>
public class UpdateVoiceSpeakerHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UpdateVoiceSpeakerCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(UpdateVoiceSpeakerCommand request, CancellationToken cancellationToken)
	{
		var speaker = await dbContext.VoiceSpeakers.FirstOrDefaultAsync(s => s.Id == request.SpeakerId, cancellationToken);
		if (speaker is null)
		{
			return VoiceErrors.SpeakerNotFound;
		}

		var member = await VoiceAssignment.CheckMemberAsync(dbContext, request.UserId, cancellationToken);
		if (member.IsError)
		{
			return member.Errors;
		}

		speaker.UserId = request.UserId;
		speaker.Alias = VoiceAssignment.CleanAlias(request.Alias);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return Result.Success;
	}

	#endregion
}
