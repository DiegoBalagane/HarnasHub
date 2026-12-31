using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.StopVoiceRecording;

/// <summary>Ends the running recording. Coach/Manager only.</summary>
public record StopVoiceRecordingCommand : IRequest<ErrorOr<Success>>;
