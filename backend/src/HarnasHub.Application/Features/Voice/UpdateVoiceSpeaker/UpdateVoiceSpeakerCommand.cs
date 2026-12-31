using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceSpeaker;

/// <summary>Who a Discord account is, always; both null restores the automatic name. Coach/Manager only.</summary>
public record UpdateVoiceSpeakerCommand(Guid SpeakerId, Guid? UserId, string? Alias) : IRequest<ErrorOr<Success>>;
