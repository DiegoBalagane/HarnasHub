#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Infrastructure.BackgroundServices;

/// <summary>The recalculation of the pro reference values at application start.</summary>
public class ProBenchmarkRecalculationServiceTests
{
	#region Public Methods

	[Fact]
	public async Task Replaces_values_computed_by_older_rules()
	{
		await using var db = TestApplicationDbContext.Create();
		var demo = TrainingTimelines.Demo(1);
		var players = Enumerable.Range(1, 5)
			.Select(id => new PlayerMetrics(id, "", [new PlayerMetric(PlayerMetricId.Kast, MapSide.T, null, 6, 10, true)]))
			.ToList();
		demo.PlayerMetricsJson = ProMetricsJson.Serialize(new MatchPlayerMetrics(MapName.Mirage, players), id => id);
		db.TrainingDemos.Add(demo);
		var old = Old();
		db.ProBenchmarks.Add(old);
		await db.SaveChangesAsync(CancellationToken.None);

		var benchmarkLock = await RunAsync(db);

		Assert.Equal((1, 1, 1), (benchmarkLock.Acquired, benchmarkLock.Committed, benchmarkLock.Released));
		Assert.DoesNotContain(db.ProBenchmarks, b => b.Id == old.Id);
		Assert.Equal(2, db.ProBenchmarks.Count());
		Assert.All(db.ProBenchmarks, b => Assert.Equal((0.6, true), (b.Median!.Value, b.SmallSample)));
	}

	[Fact]
	public async Task Does_nothing_without_demos_with_metrics()
	{
		await using var db = TestApplicationDbContext.Create();
		db.TrainingDemos.Add(TrainingTimelines.Demo(1));
		var old = Old();
		db.ProBenchmarks.Add(old);
		await db.SaveChangesAsync(CancellationToken.None);

		var benchmarkLock = await RunAsync(db);

		Assert.Equal((1, 0, 1), (benchmarkLock.Acquired, benchmarkLock.Committed, benchmarkLock.Released));
		Assert.Equal(old.Id, Assert.Single(db.ProBenchmarks).Id);
	}

	#endregion

	#region Private Methods

	private static ProBenchmark Old() => new() { Id = Guid.NewGuid(), MetricId = (int)PlayerMetricId.Kast, Variant = "" };

	private static async Task<TestProBenchmarkLock> RunAsync(TestApplicationDbContext db)
	{
		// Registered as an instance, so disposing the service's scope leaves the test's context alive.
		var benchmarkLock = new TestProBenchmarkLock();
		await using var provider = new ServiceCollection()
			.AddSingleton<IApplicationDbContext>(db)
			.AddSingleton<IProBenchmarkLock>(benchmarkLock)
			.BuildServiceProvider();
		var service = new ProBenchmarkRecalculationService(
			provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<ProBenchmarkRecalculationService>.Instance);

		await service.StartAsync(CancellationToken.None);
		await service.ExecuteTask!;
		return benchmarkLock;
	}

	#endregion
}
