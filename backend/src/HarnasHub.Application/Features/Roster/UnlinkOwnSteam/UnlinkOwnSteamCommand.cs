using ErrorOr;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Roster.UnlinkOwnSteam;

/// <summary>Disconnects the caller's Steam account; saved statistics stay.</summary>
public record UnlinkOwnSteamCommand : IRequest<ErrorOr<TeamMemberDto>>;
