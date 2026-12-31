using ErrorOr;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Voice.GetVoiceRecording;

/// <summary>One recording with its tracks and temporary file addresses.</summary>
public record GetVoiceRecordingQuery(Guid Id) : IRequest<ErrorOr<VoiceRecordingDetailsDto>>;
