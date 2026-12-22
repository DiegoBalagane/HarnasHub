#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Tests.Application.Features.MatchAnalysis;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Infrastructure.BackgroundServices;

/// <summary>The one-off computation of metrics for matches attached before they were stored.</summary>
public class PlayerMetricBackfillServiceTests
{
	#region Public Methods

	[Fact]
	public async Task Fills_only_the_matches_without_rows()
	{
		await using var db = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var old = await SeedAsync(db, storage);
		var done = await SeedAsync(db, storage);
		db.PlayerMatchMetrics.RemoveRange(db.PlayerMatchMetrics.Where(m => m.MatchResultId == old));
		await db.SaveChangesAsync(CancellationToken.None);
		var untouched = db.PlayerMatchMetrics.Select(m => m.Id).Order().ToList();

		await RunAsync(db, storage);

		Assert.Contains(db.PlayerMatchMetrics, m => m.MatchResultId == old);
		Assert.Equal(untouched, db.PlayerMatchMetrics.Where(m => m.MatchResultId == done).Select(m => m.Id).Order().ToList());
	}

	[Fact]
	public async Task Unreadable_timeline_does_not_stop_the_others()
	{
		await using var db = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var broken = await SeedAsync(db, storage);
		var good = await SeedAsync(db, storage);
		db.PlayerMatchMetrics.RemoveRange(db.PlayerMatchMetrics);
		db.MatchDemoAnalyses.Single(a => a.MatchResultId == broken).ObjectKey = "matches/missing";
		await db.SaveChangesAsync(CancellationToken.None);

		await RunAsync(db, storage);

		Assert.Equal([good], db.PlayerMatchMetrics.Select(m => m.MatchResultId).Distinct().ToList());
	}

	#endregion

	#region Private Methods

	private static async Task<Guid> SeedAsync(TestApplicationDbContext db, TestFileStorage storage)
	{
		var match = MatchTimelineFactory.Result(1, 0);
		db.MatchResults.Add(match);
		await db.SaveChangesAsync(CancellationToken.None);

		var timeline = MatchTimelineFactory.Timeline(
			[MatchTimelineFactory.Round(1, MapSide.T)], null, [MatchTimelineFactory.Kill(1, 1, 3, isOpening: true)]);
		await MatchTimelineAttacher.AttachAsync(
			db, storage, match.Id, timeline, DemoTimelineSerializer.CurrentParserVersion, DemoTimelineFactory.TeamA, CancellationToken.None);
		return match.Id;
	}

	private static async Task RunAsync(TestApplicationDbContext db, TestFileStorage storage)
	{
		// Registered as an instance, so disposing the service's scopes leaves the test's context alive.
		await using var provider = new ServiceCollection().AddSingleton<IApplicationDbContext>(db).BuildServiceProvider();
		var service = new PlayerMetricBackfillService(
			provider.GetRequiredService<IServiceScopeFactory>(), storage, NullLogger<PlayerMetricBackfillService>.Instance);

		await service.StartAsync(CancellationToken.None);
		await service.ExecuteTask!;
	}

	#endregion
}
