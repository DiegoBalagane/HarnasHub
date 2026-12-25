#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport;

/// <summary>Seeds our recorded matches with stored timelines for the opponent demo tests.</summary>
public static class OpponentMatchRows
{
	#region Public Methods

	/// <summary>A match against <paramref name="opponent"/> with its analysed timeline; <paramref name="ourTeam"/> is stored as "us".</summary>
	public static async Task<MatchResult> SeedMatchAsync(
		TestApplicationDbContext dbContext,
		TestFileStorage storage,
		DemoTimeline timeline,
		IReadOnlyList<long>? ourTeam = null,
		string opponent = "Team X",
		IReadOnlyList<long>? excluded = null,
		DateTime? playedAtUtc = null)
	{
		var result = new MatchResult
		{
			Id = Guid.NewGuid(),
			Opponent = opponent,
			MapName = "Mirage",
			OurScore = 13,
			OpponentScore = 9,
			PlayedAtUtc = playedAtUtc ?? new DateTime(2026, 11, 1, 18, 0, 0, DateTimeKind.Utc)
		};
		var key = MatchTimelineStorage.MatchKey(result.Id);
		await MatchTimelineStorage.SaveAsync(storage, key, timeline, DemoTimelineSerializer.CurrentParserVersion, CancellationToken.None);
		dbContext.MatchResults.Add(result);
		dbContext.MatchDemoAnalyses.Add(new MatchDemoAnalysis
		{
			Id = Guid.NewGuid(),
			MatchResultId = result.Id,
			ObjectKey = key,
			OurTeamSteamIds = [.. ourTeam ?? OpponentTimelineFactory.Others],
			ExcludedSteamIds = [.. excluded ?? []]
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);
		return result;
	}

	#endregion
}
