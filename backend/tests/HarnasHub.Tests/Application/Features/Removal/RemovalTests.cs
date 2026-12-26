using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Removal;

public class RemovalTests
{
	[Fact]
	public async Task Should_remove_a_result_with_its_dependents_and_files_only()
	{
		await using var db = TestApplicationDbContext.Create();
		var doomed = new MatchResult { Id = Guid.NewGuid(), Opponent = "A" };
		var kept = new MatchResult { Id = Guid.NewGuid(), Opponent = "B" };
		db.MatchResults.AddRange(doomed, kept);
		foreach (var match in new[] { doomed, kept })
		{
			db.PlayerMatchStats.Add(new PlayerMatchStat { Id = Guid.NewGuid(), MatchResultId = match.Id });
			db.PlayerMatchMetrics.Add(new PlayerMatchMetric { Id = Guid.NewGuid(), MatchResultId = match.Id });
			db.MatchInsightRatings.Add(new MatchInsightRating { Id = Guid.NewGuid(), MatchResultId = match.Id });
			db.MatchDemoAnalyses.Add(new MatchDemoAnalysis { Id = Guid.NewGuid(), MatchResultId = match.Id, ObjectKey = $"k/{match.Id}" });
		}
		await db.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		var analyses = await ResultRemoval.StageAsync(db, [doomed], CancellationToken.None);
		await db.SaveChangesAsync(CancellationToken.None);
		await ResultRemoval.DeleteFilesAsync(storage, analyses);

		Assert.Equal(kept.Id, db.MatchResults.Single().Id);
		Assert.Equal(kept.Id, db.PlayerMatchStats.Single().MatchResultId);
		Assert.Equal(kept.Id, db.PlayerMatchMetrics.Single().MatchResultId);
		Assert.Equal(kept.Id, db.MatchInsightRatings.Single().MatchResultId);
		Assert.Equal(kept.Id, db.MatchDemoAnalyses.Single().MatchResultId);
		Assert.Equal(4, storage.DeletedKeys.Count);
		Assert.All(storage.DeletedKeys, key => Assert.Contains(doomed.Id.ToString(), key));
		Assert.Contains($"matches/{doomed.Id}/key-moments.json", storage.DeletedKeys);
		Assert.Contains($"matches/{doomed.Id}/shared-notes.json", storage.DeletedKeys);
	}

	[Fact]
	public async Task Should_remove_an_event_with_its_dependents_only()
	{
		await using var db = TestApplicationDbContext.Create();
		var doomed = new Event { Id = Guid.NewGuid(), Title = "A" };
		var kept = new Event { Id = Guid.NewGuid(), Title = "B" };
		db.Events.AddRange(doomed, kept);
		foreach (var item in new[] { doomed, kept })
		{
			db.Availabilities.Add(new HarnasHub.Core.Entities.Availability { Id = Guid.NewGuid(), EventId = item.Id });
			db.EventVetoSteps.Add(new EventVetoStep { Id = Guid.NewGuid(), EventId = item.Id });
			db.EventGamePlans.Add(new EventGamePlan { Id = Guid.NewGuid(), EventId = item.Id });
			db.EventGamePlanItems.Add(new EventGamePlanItem { Id = Guid.NewGuid(), EventId = item.Id });
		}
		await db.SaveChangesAsync(CancellationToken.None);

		await EventRemoval.StageAsync(db, [doomed], CancellationToken.None);
		await db.SaveChangesAsync(CancellationToken.None);

		Assert.Equal(kept.Id, db.Events.Single().Id);
		Assert.Equal(kept.Id, db.Availabilities.Single().EventId);
		Assert.Equal(kept.Id, db.EventVetoSteps.Single().EventId);
		Assert.Equal(kept.Id, db.EventGamePlans.Single().EventId);
		Assert.Equal(kept.Id, db.EventGamePlanItems.Single().EventId);
	}
}
