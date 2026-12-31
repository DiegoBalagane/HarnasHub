using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceRecording;

/// <summary>Keeps a recording or pins it to matches; a null field stays as it is. Coach/Manager only.</summary>
public record UpdateVoiceRecordingCommand(Guid Id, bool? KeepForever, IReadOnlyList<Guid>? LinkedMatchIds)
	: IRequest<ErrorOr<Success>>;
