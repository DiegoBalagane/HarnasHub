#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.SetProRoles;

/// <summary>Replaces the pro players' roles with those of a role file in the benchmark tool's format. Manager only.
/// The SteamIDs in <paramref name="Content"/> are hashed here and never stored or logged.</summary>
public record SetProRolesCommand(string Content) : IRequest<ErrorOr<ProRolesDto>>;

/// <summary>How many players of the file got a role.</summary>
public record ProRolesDto(int Players);
