using ErrorOr;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Roster.UnlinkOwnSteam;

/// <summary>Disconnects the caller's Steam account; saved statistics stay.
/// <paramref name="PreviousBelongedToMember"/> says a manually entered account really was theirs.</summary>
public record UnlinkOwnSteamCommand(bool PreviousBelongedToMember = false) : IRequest<ErrorOr<TeamMemberDto>>;
