#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.DeleteProRoles;

/// <summary>Removes every pro player role. Manager only.</summary>
public record DeleteProRolesCommand : IRequest<ErrorOr<Deleted>>;
