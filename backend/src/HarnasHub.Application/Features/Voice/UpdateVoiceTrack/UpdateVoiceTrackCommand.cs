using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceTrack;

/// <summary>Who a track is, in this recording only; both null restores the automatic name. Coach/Manager only.</summary>
public record UpdateVoiceTrackCommand(Guid TrackId, Guid? UserId, string? Alias) : IRequest<ErrorOr<Success>>;
