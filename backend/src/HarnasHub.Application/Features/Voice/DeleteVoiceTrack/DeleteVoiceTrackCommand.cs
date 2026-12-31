using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.DeleteVoiceTrack;

/// <summary>Removes one person's sound from a recording: the person recorded, or a Coach/Manager.</summary>
public record DeleteVoiceTrackCommand(Guid TrackId) : IRequest<ErrorOr<Success>>;
