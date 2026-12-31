#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Infrastructure.BackgroundServices;

/// <summary>Team measures of demos stored before they existed.</summary>
public class TeamStatsBackfillServiceTests
{
	#region Public Methods

	[Fact]
	public async Task Computes_the_measures_once_and_leaves_an_unreadable_demo_waiting()
	{
		await using var db = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var readable = TrainingTimelines.Demo(1);
		var missing = TrainingTimelines.Demo(2);
		await TrainingTimelines.StoreAsync(storage, readable.TimelineObjectKey, TrainingTimelines.Game());
		db.TrainingDemos.AddRange(readable, missing);
		await db.SaveChangesAsync(CancellationToken.None);

		var first = await RunAsync(db, storage);
		var second = await RunAsync(db, storage);

		Assert.Equal((1, 1), (first.Acquired, first.Committed));
		Assert.Equal(0, second.Acquired);
		Assert.Equal(TeamStatsJson.Version, readable.TeamStatsVersion);
		Assert.NotEmpty(TeamStatsJson.Deserialize(readable.TeamStatsJson!));
		Assert.Null(missing.TeamStatsVersion);
	}

	#endregion

	#region Private Methods

	private static async Task<TestProBenchmarkLock> RunAsync(TestApplicationDbContext db, TestFileStorage storage)
	{
		// Registered as an instance, so disposing the service's scope leaves the test's context alive.
		var benchmarkLock = new TestProBenchmarkLock();
		await using var provider = new ServiceCollection()
			.AddSingleton<IApplicationDbContext>(db)
			.AddSingleton<IProBenchmarkLock>(benchmarkLock)
			.BuildServiceProvider();
		var service = new TeamStatsBackfillService(
			provider.GetRequiredService<IServiceScopeFactory>(), storage, NullLogger<TeamStatsBackfillService>.Instance,
			TimeSpan.Zero);

		await service.StartAsync(CancellationToken.None);
		await service.ExecuteTask!;
		return benchmarkLock;
	}

	#endregion
}
