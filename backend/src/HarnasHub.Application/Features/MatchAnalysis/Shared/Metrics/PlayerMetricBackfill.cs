#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Finds the matches attached before metrics were stored.</summary>
public static class PlayerMetricBackfill
{
	#region Public Methods

	/// <summary>Matches that have a timeline but no metric rows. A match whose team can't be determined never gets rows,
	/// so it is returned again the next time.</summary>
	public static async Task<IReadOnlyList<(Guid MatchResultId, IReadOnlyList<long> ExcludedSteamIds)>> FindPendingAsync(
		IApplicationDbContext dbContext, CancellationToken cancellationToken)
	{
		var pending = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => !dbContext.PlayerMatchMetrics.Any(m => m.MatchResultId == a.MatchResultId))
			.OrderBy(a => a.CreatedAtUtc)
			.ToListAsync(cancellationToken);

		return pending.Select(a => (a.MatchResultId, (IReadOnlyList<long>)a.ExcludedSteamIds)).ToList();
	}

	#endregion
}
