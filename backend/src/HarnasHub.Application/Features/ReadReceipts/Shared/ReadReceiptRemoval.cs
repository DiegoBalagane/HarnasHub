#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ReadReceipts.Shared;

/// <summary>Forgets who read something once it changed or went away.</summary>
public static class ReadReceiptRemoval
{
	#region Public Methods

	/// <summary>Marks the receipts of the targets as removed; the caller saves.</summary>
	public static async Task StageAsync(
		IApplicationDbContext dbContext, ReadReceiptKind kind, IReadOnlyCollection<Guid> targetIds, CancellationToken cancellationToken) =>
		dbContext.ReadReceipts.RemoveRange(
			await dbContext.ReadReceipts
				.Where(r => r.Kind == kind && targetIds.Contains(r.TargetId))
				.ToListAsync(cancellationToken));

	#endregion
}
