using ErrorOr;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;

namespace HarnasHub.Application.Features.SteamLink.CompleteSteamLink;

/// <summary>Finishes linking with the state and the <c>openid.*</c> fields Steam sent back.</summary>
public record CompleteSteamLinkCommand(string State, Dictionary<string, string> Parameters) : IRequest<ErrorOr<TeamMemberDto>>;
