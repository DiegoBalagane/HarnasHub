using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;

namespace HarnasHub.Application.Features.Voice.StopVoiceRecording;

/// <summary>Handles <see cref="StopVoiceRecordingCommand"/>.</summary>
public class StopVoiceRecordingHandler(IVoiceRecorder recorder) : IRequestHandler<StopVoiceRecordingCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public Task<ErrorOr<Success>> Handle(StopVoiceRecordingCommand request, CancellationToken cancellationToken) =>
		// Not cancellable: ending writes files and must not stop halfway.
		recorder.StopAsync(CancellationToken.None);

	#endregion
}
