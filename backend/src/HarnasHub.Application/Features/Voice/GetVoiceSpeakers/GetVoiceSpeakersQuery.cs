using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.GetVoiceSpeakers;

/// <summary>Everyone ever heard. Coach/Manager only.</summary>
public record GetVoiceSpeakersQuery : IRequest<ErrorOr<IReadOnlyList<VoiceSpeakerDto>>>;

/// <summary>A person heard, with the name shown for new recordings.</summary>
public record VoiceSpeakerDto(Guid Id, string Name, string DiscordName, Guid? UserId, string? Alias, bool IsUnknown);
