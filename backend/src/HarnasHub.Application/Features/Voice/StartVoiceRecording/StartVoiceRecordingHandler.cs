using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;

namespace HarnasHub.Application.Features.Voice.StartVoiceRecording;

/// <summary>Handles <see cref="StartVoiceRecordingCommand"/>.</summary>
public class StartVoiceRecordingHandler(IVoiceRecorder recorder, ICurrentUserService currentUser)
	: IRequestHandler<StartVoiceRecordingCommand, ErrorOr<Guid>>
{
	#region Public Methods

	/// <inheritdoc />
	public Task<ErrorOr<Guid>> Handle(StartVoiceRecordingCommand request, CancellationToken cancellationToken) =>
		// Not cancellable: a closed tab must not leave the bot halfway onto a channel.
		recorder.StartAsync(request.ChannelId, currentUser.UserId, CancellationToken.None);

	#endregion
}
