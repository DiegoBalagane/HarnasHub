#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.SetProRoles;

/// <summary>Handles <see cref="SetProRolesCommand"/>: the roles and the values that depend on them are saved together.</summary>
public class SetProRolesHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IPlayerKeyProvider playerKeys,
	ILogger<SetProRolesHandler> logger) : IRequestHandler<SetProRolesCommand, ErrorOr<ProRolesDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ProRolesDto>> Handle(SetProRolesCommand request, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return RoundModelErrors.StorageNotConfigured();
		}

		RoleMap file;
		try
		{
			file = RoleMap.Parse(request.Content);
		}
		catch (RoleFileException ex)
		{
			return ProBenchmarkErrors.InvalidRoleFile(ex.Message);
		}

		try
		{
			using var _ = await ProBenchmarkStore.LockAsync(cancellationToken);
			var hasMetrics = await dbContext.TrainingDemos.AnyAsync(d => d.PlayerMetricsJson != null, cancellationToken);
			if (await playerKeys.GetHasherAsync(!hasMetrics, cancellationToken) is not { } hash)
			{
				return ProBenchmarkErrors.PlayerKeyMissing();
			}

			var roles = RoleMap.FromEntries(file.Entries.Select(e => (hash(e.PlayerId), e.Scope, e.Role)));
			dbContext.ProPlayerRoles.RemoveRange(await dbContext.ProPlayerRoles.ToListAsync(cancellationToken));
			dbContext.ProPlayerRoles.AddRange(roles.Entries.Select(e => new ProPlayerRole
			{
				Id = Guid.NewGuid(),
				PlayerKey = e.PlayerId,
				Scope = e.Scope,
				Role = e.Role
			}));
			await ProBenchmarkStore.RecalculateAsync(dbContext, cancellationToken, roles: roles);
			await dbContext.SaveChangesAsync(cancellationToken);

			return new ProRolesDto(roles.Entries.Select(e => e.PlayerId).Distinct().Count());
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// The request is not logged: it holds SteamIDs.
			logger.LogError(ex, "Nie udało się zapisać ról graczy pro");
			return ProBenchmarkErrors.SaveFailed();
		}
	}

	#endregion
}
