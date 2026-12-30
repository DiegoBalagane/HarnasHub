using ErrorOr;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Nades.AddNade;

/// <summary>Adds a nade lineup entry to the team's library. Any authenticated player can contribute.
/// An empty <paramref name="Title"/> is replaced by one built from the type and the map zones.</summary>
public record AddNadeCommand(
	MapName MapName,
	GrenadeType Type,
	string? Title,
	string? Description,
	string? YoutubeUrl,
	MapSide? Side = null,
	float? LandingX = null,
	float? LandingY = null,
	float? ThrowX = null,
	float? ThrowY = null) : IRequest<ErrorOr<NadeEntryDto>>;
