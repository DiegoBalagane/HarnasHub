using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.DeleteVoiceRecording;

/// <summary>Removes a whole recording with its files. Coach/Manager only.</summary>
public record DeleteVoiceRecordingCommand(Guid Id) : IRequest<ErrorOr<Success>>;
