#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>One group of the rating count: how many verdicts of one kind an insight code received.</summary>
public record InsightVerdictCount(string InsightCode, InsightVerdict Verdict, int Count);

/// <summary>Counts the coaches' verdicts on rule insights, per insight type.</summary>
public static class InsightRatingHistory
{
	#region Public Fields

	/// <summary>Start of the code of a model-written finding; that feature is gone but its ratings stay stored.</summary>
	public const string ModelFindingPrefix = "ai-";

	#endregion

	#region Public Methods

	/// <summary>The grouped count, leaving out model findings, added findings and the match being looked at.</summary>
	public static IQueryable<InsightVerdictCount> Query(IApplicationDbContext dbContext, Guid exceptMatchId) =>
		dbContext.MatchInsightRatings
			.Where(r => r.MatchResultId != exceptMatchId && r.InsightCode != null && r.Verdict != null
				&& !r.InsightCode.StartsWith(ModelFindingPrefix))
			.GroupBy(r => new { r.InsightCode, r.Verdict })
			.Select(g => new InsightVerdictCount(g.Key.InsightCode!, g.Key.Verdict!.Value, g.Count()));

	/// <summary>Verdict counts keyed by insight code, over every match but <paramref name="exceptMatchId"/>.</summary>
	public static async Task<IReadOnlyDictionary<string, InsightRatingTally>> LoadAsync(
		IApplicationDbContext dbContext, Guid exceptMatchId, CancellationToken cancellationToken)
	{
		var counts = await Query(dbContext, exceptMatchId).ToListAsync(cancellationToken);

		return counts
			.GroupBy(c => c.InsightCode, StringComparer.Ordinal)
			.ToDictionary(
				g => g.Key,
				g => new InsightRatingTally(
					g.Where(c => c.Verdict == InsightVerdict.Accurate).Sum(c => c.Count),
					g.Where(c => c.Verdict == InsightVerdict.Inaccurate).Sum(c => c.Count),
					g.Where(c => c.Verdict == InsightVerdict.Irrelevant).Sum(c => c.Count)),
				StringComparer.Ordinal);
	}

	#endregion
}
