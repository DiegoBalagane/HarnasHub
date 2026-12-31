using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Voice.DeleteMyVoiceTracks;

/// <summary>Removes everything recorded from the caller's Discord account; returns how many tracks went.</summary>
public record DeleteMyVoiceTracksCommand : IRequest<ErrorOr<DeletedVoiceTracksDto>>;

/// <summary>Number of removed tracks.</summary>
public record DeletedVoiceTracksDto(int Deleted);
