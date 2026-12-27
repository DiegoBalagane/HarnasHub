#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Results.Shared;

/// <summary>Removes results with everything loosely linked to them, for one result or many in the same number of queries.
/// There's no FK between the stat lines, metrics, ratings or demo timeline and <c>MatchResult</c> (a loose link, like the
/// rest of this app's cross-entity references), so they have to be deleted explicitly or they'd outlive the result.</summary>
public static class ResultRemoval
{
	#region Public Methods

	/// <summary>Marks the results and their dependents as removed (the caller saves) and returns the demo analyses whose
	/// files are to be deleted afterwards with <see cref="DeleteFilesAsync"/>.</summary>
	public static async Task<List<MatchDemoAnalysis>> StageAsync(
		IApplicationDbContext dbContext, IReadOnlyCollection<MatchResult> results, CancellationToken cancellationToken)
	{
		if (results.Count == 0)
		{
			return [];
		}

		var ids = results.Select(r => r.Id).ToList();
		dbContext.PlayerMatchStats.RemoveRange(
			await dbContext.PlayerMatchStats.Where(s => ids.Contains(s.MatchResultId)).ToListAsync(cancellationToken));
		dbContext.PlayerMatchMetrics.RemoveRange(
			await dbContext.PlayerMatchMetrics.Where(m => ids.Contains(m.MatchResultId)).ToListAsync(cancellationToken));
		dbContext.MatchInsightRatings.RemoveRange(
			await dbContext.MatchInsightRatings.Where(r => ids.Contains(r.MatchResultId)).ToListAsync(cancellationToken));

		var analyses = await dbContext.MatchDemoAnalyses.Where(a => ids.Contains(a.MatchResultId)).ToListAsync(cancellationToken);
		dbContext.MatchDemoAnalyses.RemoveRange(analyses);
		dbContext.RoundComments.RemoveRange(
			await dbContext.RoundComments.Where(c => ids.Contains(c.MatchResultId)).ToListAsync(cancellationToken));
		dbContext.MatchResults.RemoveRange(results);
		return analyses;
	}

	/// <summary>Deletes the stored timeline, key moments approval and old report of each removed analysis, best-effort.</summary>
	public static async Task DeleteFilesAsync(IFileStorage fileStorage, IEnumerable<MatchDemoAnalysis> analyses)
	{
		if (!fileStorage.IsConfigured)
		{
			return;
		}

		foreach (var analysis in analyses)
		{
			try
			{
				await fileStorage.DeleteAsync(analysis.ObjectKey, CancellationToken.None);
				await fileStorage.DeleteAsync(StorageKeys.RetiredMatchReport(analysis.MatchResultId), CancellationToken.None);
				await fileStorage.DeleteAsync(StorageKeys.KeyMomentsApproval(analysis.MatchResultId), CancellationToken.None);
				await fileStorage.DeleteAsync(StorageKeys.SharedCoachNotes(analysis.MatchResultId), CancellationToken.None);
			}
			catch (Exception)
			{
				// Best-effort — an orphaned timeline file is harmless and never read again.
			}
		}
	}

	#endregion
}
