namespace HarnasHub.Application.Features.SteamLink.Shared;

/// <summary>Where the browser has to go to sign in on Steam.</summary>
public record SteamLinkStartDto(string AuthorizationUrl);
