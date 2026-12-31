using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.StartVoiceRecording;

/// <summary>Records the given voice channel. Coach/Manager only.</summary>
public record StartVoiceRecordingCommand(string ChannelId) : IRequest<ErrorOr<Guid>>;
