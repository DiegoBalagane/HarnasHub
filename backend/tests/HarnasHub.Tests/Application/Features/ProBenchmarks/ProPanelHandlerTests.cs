#region Usings

using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.DismissProDemoJob;
using HarnasHub.Application.Features.ProBenchmarks.GetProBenchmarks;
using HarnasHub.Application.Features.ProBenchmarks.GetProDemos;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks;

/// <summary>The upload list and the stored values of the pro demo tab.</summary>
public class ProPanelHandlerTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task The_list_shows_unfinished_failed_and_duplicate_uploads_and_only_finished_ones_can_be_removed()
	{
		_db.TrainingDemos.Add(TrainingTimelines.Demo(1));
		var queued = Job(BackgroundJobStatus.Queued, "a.dem");
		var failed = Job(BackgroundJobStatus.Failed, "b.dem", error: "zła demka");
		var duplicate = Job(BackgroundJobStatus.Succeeded, "c.dem", result: """{"demo":null,"duplicateReason":"Ten plik jest już dodany."}""");
		var added = Job(BackgroundJobStatus.Succeeded, "d.dem", result: """{"demo":null,"duplicateReason":null}""");
		var old = Job(BackgroundJobStatus.Failed, "e.dem");
		old.CreatedAtUtc = DateTime.UtcNow.AddDays(-8);
		var other = Job(BackgroundJobStatus.Failed, "f.dem");
		other.Kind = JobKinds.AnalyzeOpponentDemo;
		_db.BackgroundJobs.AddRange(queued, failed, duplicate, added, old, other);
		await _db.SaveChangesAsync(CancellationToken.None);

		var list = (await new GetProDemosHandler(_db, _storage).Handle(new GetProDemosQuery(), CancellationToken.None)).Value;
		var dismiss = new DismissProDemoJobHandler(_db);
		var running = await dismiss.Handle(new DismissProDemoJobCommand(queued.Id), CancellationToken.None);
		var foreign = await dismiss.Handle(new DismissProDemoJobCommand(other.Id), CancellationToken.None);
		var removed = await dismiss.Handle(new DismissProDemoJobCommand(failed.Id), CancellationToken.None);

		Assert.Single(list.Demos);
		Assert.Equal(["a.dem", "b.dem", "c.dem"], list.Jobs.Select(j => j.FileName).Order());
		Assert.Equal("zła demka", list.Jobs.Single(j => j.FileName == "b.dem").Error);
		Assert.Equal("Ten plik jest już dodany.", list.Jobs.Single(j => j.FileName == "c.dem").DuplicateReason);
		Assert.True(running.IsError);
		Assert.True(foreign.IsError);
		Assert.False(removed.IsError);
		Assert.Equal(5, await _db.BackgroundJobs.CountAsync());
	}

	[Fact]
	public async Task Values_are_listed_with_the_sample_minimum_of_their_level()
	{
		_db.ProBenchmarks.AddRange(
			Value(PlayerMetricId.Kast, 0.7, small: false),
			Value(PlayerMetricId.EarlyDeaths, 0.2, small: true),
			Value(PlayerMetricId.Adr, null, small: false),
			Value(PlayerMetricId.RepeatedDeathZone, null, small: false));
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new GetProBenchmarksHandler(_db).Handle(new GetProBenchmarksQuery(), CancellationToken.None);

		Assert.Equal(BenchmarkRow.DefaultMinimumPlayers, result.Value.MinimumPlayers);
		Assert.Equal((5, 40), (result.Value.MinimumPlayerSample, result.Value.MinimumTotalSample));
		Assert.Equal(
			[
				(PlayerMetricId.Kast, 100, false), (PlayerMetricId.EarlyDeaths, 5, true),
				(PlayerMetricId.RepeatedDeathZone, 30, false), (PlayerMetricId.Adr, 5, false)
			],
			result.Value.Values.Select(v => (v.Metric, v.MinimumSample, v.SmallSample)));
		Assert.All(result.Value.Values, v => Assert.Null(v.Variant));
	}

	[Fact]
	public void The_file_name_is_limited()
	{
		var command = new AnalyzeTrainingDemoCommand(
			"demos/0123456789abcdef0123456789abcdef", DateTime.UtcNow, "HLTV", new string('a', 201));

		Assert.False(new AnalyzeTrainingDemoCommandValidator().Validate(command).IsValid);
	}

	#endregion

	#region Private Methods

	private static ProBenchmark Value(PlayerMetricId id, double? median, bool small) => new()
	{
		Id = Guid.NewGuid(),
		MetricId = (int)id,
		Variant = "",
		Median = median,
		SmallSample = small
	};

	private static BackgroundJob Job(BackgroundJobStatus status, string fileName, string? error = null, string? result = null) => new()
	{
		Id = Guid.NewGuid(),
		Kind = JobKinds.AnalyzeTrainingDemo,
		Status = status,
		PayloadJson = System.Text.Json.JsonSerializer.Serialize(
			new AnalyzeTrainingDemoCommand("demos/x", DateTime.UtcNow, "HLTV", fileName), JobJson.Options),
		ErrorMessage = error,
		ResultJson = result,
		CreatedAtUtc = DateTime.UtcNow
	};

	#endregion
}
