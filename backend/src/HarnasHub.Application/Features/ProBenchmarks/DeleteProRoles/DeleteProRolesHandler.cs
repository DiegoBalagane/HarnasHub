#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.DeleteProRoles;

/// <summary>Handles <see cref="DeleteProRolesCommand"/> and recalculates the values without role groups.</summary>
public class DeleteProRolesHandler(IApplicationDbContext dbContext)
	: IRequestHandler<DeleteProRolesCommand, ErrorOr<Deleted>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Deleted>> Handle(DeleteProRolesCommand request, CancellationToken cancellationToken)
	{
		using var _ = await ProBenchmarkStore.LockAsync(cancellationToken);
		dbContext.ProPlayerRoles.RemoveRange(await dbContext.ProPlayerRoles.ToListAsync(cancellationToken));
		await ProBenchmarkStore.RecalculateAsync(dbContext, cancellationToken, roles: RoleMap.Empty);
		await dbContext.SaveChangesAsync(cancellationToken);

		return Result.Deleted;
	}

	#endregion
}
