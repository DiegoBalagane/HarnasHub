using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Admin.SendDiscordTest;

/// <summary>Posts a test message to one Discord channel's webhook (Manager only, enforced by the endpoint).</summary>
public record SendDiscordTestCommand(DiscordChannel Channel) : IRequest<ErrorOr<Success>>;
