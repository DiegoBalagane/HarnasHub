using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Auth.LogoutEverywhere;

/// <summary>Ends every session of the caller: all tokens issued so far stop working and live connections are closed.</summary>
public record LogoutEverywhereCommand : IRequest<ErrorOr<Success>>;
