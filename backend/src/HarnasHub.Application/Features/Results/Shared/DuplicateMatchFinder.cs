using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundModel.Shared;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Results.Shared;

/// <summary>An already logged match that was played in the same game as an analysed demo.</summary>
public record DuplicateMatchDto(Guid MatchResultId, string Opponent, DateTime PlayedAtUtc);

/// <summary>Finds the logged match whose timeline is the same game as a freshly parsed demo, whatever the file is called.</summary>
public static class DuplicateMatchFinder
{
	#region Public Methods

	/// <summary>The first such match other than <paramref name="ignoredMatchResultId"/>, or null. Only matches with as many
	/// rounds are opened.</summary>
	public static async Task<DuplicateMatchDto?> FindAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, DemoTimeline timeline, CancellationToken cancellationToken,
		Guid? ignoredMatchResultId = null)
	{
		if (!fileStorage.IsConfigured || timeline.Rounds.Count == 0)
		{
			return null;
		}

		var candidates = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => a.RoundsCount == timeline.Rounds.Count && a.MatchResultId != ignoredMatchResultId)
			.Join(dbContext.MatchResults.AsNoTracking(), a => a.MatchResultId, r => r.Id,
				(a, r) => new { a.Id, a.ObjectKey, a.CreatedAtUtc, a.ExcludedSteamIds, MatchResultId = r.Id, r.Opponent, r.PlayedAtUtc })
			.OrderByDescending(c => c.PlayedAtUtc)
			.ToListAsync(cancellationToken);
		if (candidates.Count == 0)
		{
			return null;
		}

		var signature = RoundModelKeys.GameSignature(timeline);
		foreach (var candidate in candidates)
		{
			var info = await OwnMatchSignatures.GetAsync(
				fileStorage, candidate.Id, candidate.ObjectKey, candidate.CreatedAtUtc, candidate.ExcludedSteamIds, cancellationToken);
			if (info?.Signature == signature)
			{
				return new DuplicateMatchDto(candidate.MatchResultId, candidate.Opponent, candidate.PlayedAtUtc);
			}
		}

		return null;
	}

	#endregion
}
