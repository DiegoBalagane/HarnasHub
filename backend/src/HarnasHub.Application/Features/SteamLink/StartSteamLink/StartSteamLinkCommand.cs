using ErrorOr;
using HarnasHub.Application.Features.SteamLink.Shared;
using MediatR;

namespace HarnasHub.Application.Features.SteamLink.StartSteamLink;

/// <summary>Starts linking the caller's account with Steam.</summary>
public record StartSteamLinkCommand : IRequest<ErrorOr<SteamLinkStartDto>>;
