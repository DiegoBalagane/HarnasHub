#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.Jobs.StartJob;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.ActivateModelVersion;
using HarnasHub.Application.Features.RoundModel.CancelTraining;
using HarnasHub.Application.Features.RoundModel.DeactivateModel;
using HarnasHub.Application.Features.RoundModel.DeleteTrainingDemo;
using HarnasHub.Application.Features.RoundModel.GetModelVersions;
using HarnasHub.Application.Features.RoundModel.GetTrainingDemos;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Application.Features.RoundModel.TrainRoundModel;
using HarnasHub.Application.Features.RoundModel.UpdateTrainingDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class ModelPanelHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task GetTrainingDemos_CountsPerMapAndSaysWhenTrainingIsPossible()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		dbContext.TrainingDemos.AddRange(Enumerable.Range(1, 100).Select(i => TrainingTimelines.Demo(i, rounds: 19)));
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var handler = new GetTrainingDemosHandler(dbContext, new TestFileStorage());

		var tooFewRounds = (await handler.Handle(new GetTrainingDemosQuery(), CancellationToken.None)).Value;
		(await dbContext.TrainingDemos.FirstAsync()).RoundsCount = 200;
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var enough = (await handler.Handle(new GetTrainingDemosQuery(), CancellationToken.None)).Value;

		Assert.False(tooFewRounds.CanTrain);
		Assert.True(enough.CanTrain);
		Assert.Equal(100, enough.Maps.Single(m => m.Map == MapName.Mirage).Demos);
		Assert.Equal((100, 0, 100), (enough.MatchCount, enough.OwnMatchCount, enough.Demos.Count));
	}

	[Fact]
	public async Task UpdateAndDelete_ChangeTheRowAndRemoveTheFile()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var demo = TrainingTimelines.Demo(1);
		dbContext.TrainingDemos.Add(demo);
		dbContext.RoundModelVersions.Add(Version(1));
		await dbContext.SaveChangesAsync(CancellationToken.None);
		storage.Objects[demo.TimelineObjectKey] = [1];
		var date = new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc);

		var updated = await new UpdateTrainingDemoHandler(dbContext)
			.Handle(new UpdateTrainingDemoCommand(demo.Id, date, " FACEIT "), CancellationToken.None);
		var deleter = new DeleteTrainingDemoHandler(dbContext, storage, new TestProBenchmarkLock(), NullLogger<DeleteTrainingDemoHandler>.Instance);
		var deleted = await deleter.Handle(new DeleteTrainingDemoCommand(demo.Id), CancellationToken.None);
		var again = await deleter.Handle(new DeleteTrainingDemoCommand(demo.Id), CancellationToken.None);

		Assert.Equal((date, "FACEIT"), (updated.Value.PlayedAtUtc, updated.Value.Source));
		Assert.False(deleted.IsError);
		Assert.Equal("RoundModel.DemoNotFound", again.FirstError.Code);
		Assert.Empty(storage.Objects);
		Assert.Single(dbContext.RoundModelVersions);
		Assert.False(new UpdateTrainingDemoCommandValidator().Validate(new UpdateTrainingDemoCommand(demo.Id, default, "")).IsValid);
	}

	[Fact]
	public async Task Activate_SwitchesOnOnlyAPassedCompatibleVersion()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var first = Version(1);
		var second = Version(2);
		var failed = Version(3, passed: false);
		var outdated = Version(4, featureVersion: RoundFeatures.Version + 1);
		var learnedFromUs = Version(5);
		learnedFromUs.OwnMatchCount = 2;
		dbContext.RoundModelVersions.AddRange(first, second, failed, outdated, learnedFromUs);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var handler = new ActivateModelVersionHandler(dbContext, NullLogger<ActivateModelVersionHandler>.Instance);
		async Task<string?> Activate(Guid id) =>
			await handler.Handle(new ActivateModelVersionCommand(id), CancellationToken.None) is { IsError: true } error
				? error.FirstError.Code
				: null;

		Assert.Null(await Activate(first.Id));
		Assert.Null(await Activate(second.Id));
		Assert.Equal("RoundModel.VersionNotPassed", await Activate(failed.Id));
		Assert.Equal("RoundModel.FeatureVersionMismatch", await Activate(outdated.Id));
		Assert.Equal("RoundModel.VersionNotFound", await Activate(Guid.NewGuid()));
		Assert.Equal("RoundModel.LearnedFromOwnMatches", await Activate(learnedFromUs.Id));
		Assert.Equal(second.Id, (await dbContext.RoundModelVersions.SingleAsync(v => v.IsActive)).Id);
		Assert.Equal(2, (await ActiveRoundModel.LoadAsync(dbContext, CancellationToken.None))!.Number);

		await new DeactivateModelHandler(dbContext).Handle(new DeactivateModelCommand(), CancellationToken.None);

		Assert.Null(await ActiveRoundModel.LoadAsync(dbContext, CancellationToken.None));
	}

	[Fact]
	public async Task Versions_ListNewestFirstWithTheTrainingInProgress()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		dbContext.RoundModelVersions.AddRange(Version(1), Version(2, featureVersion: RoundFeatures.Version + 1));
		var job = Job(BackgroundJobStatus.Running);
		dbContext.BackgroundJobs.Add(job);
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = (await new GetModelVersionsHandler(dbContext).Handle(new GetModelVersionsQuery(), CancellationToken.None)).Value;

		Assert.Equal([2, 1], result.Versions.Select(v => v.Number));
		Assert.False(result.Versions[0].Compatible);
		Assert.Equal(job.Id, result.TrainingJobId);
	}

	[Fact]
	public async Task Training_StartsOnlyOnceAndCanBeCancelled()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var services = new ServiceCollection().BuildServiceProvider();
		var start = new StartJobHandler(dbContext, new IgnoringQueue(), new TestCurrentUserService(Guid.NewGuid()), services);
		var cancellations = new JobCancellations();

		var first = await start.Handle(new StartJobCommand(new TrainRoundModelCommand()), CancellationToken.None);
		var second = await start.Handle(new StartJobCommand(new TrainRoundModelCommand()), CancellationToken.None);
		await new CancelRoundModelTrainingHandler(dbContext, cancellations, new TestRealtimeNotifier())
			.Handle(new CancelRoundModelTrainingCommand(), CancellationToken.None);

		Assert.Equal(JobErrors.AlreadyRunning.Code, second.FirstError.Code);
		var job = await dbContext.BackgroundJobs.SingleAsync();
		Assert.Equal((first.Value.JobId, BackgroundJobStatus.Failed, JobOutcome.CancelledMessage), (job.Id, job.Status, job.ErrorMessage));
		Assert.True(cancellations.Token(job.Id).IsCancellationRequested);
	}

	#endregion

	#region Private Methods

	private static RoundModelVersion Version(int number, bool passed = true, int? featureVersion = null)
	{
		var model = RoundModelTraining.Run(SyntheticMatches.Create(4, rounds: 2), [], DataSplit.Empty, null, false, null, CancellationToken.None).Model!;
		return new RoundModelVersion
		{
			Id = Guid.NewGuid(),
			Number = number,
			FeatureVersion = featureVersion ?? RoundFeatures.Version,
			ModelJson = (model with { FeatureVersion = featureVersion ?? RoundFeatures.Version }).ToJson(),
			EvaluationJson = JsonSerializer.Serialize(
				new ModelEvaluation(0, 0, 0, null, null, null, null, null, null, null, null, null, [], []), RoundModelJson.Options),
			SplitJson = DataSplit.Empty.ToJson(),
			Passed = passed
		};
	}

	private static BackgroundJob Job(BackgroundJobStatus status) => new()
	{
		Id = Guid.NewGuid(),
		Kind = JobKinds.TrainRoundModel,
		Status = status,
		PayloadJson = "{}",
		CreatedAtUtc = DateTime.UtcNow
	};

	#endregion

	#region Nested Types

	private sealed class IgnoringQueue : IJobQueue
	{
		public void Enqueue(Guid jobId, JobLane lane)
		{
		}
	}

	#endregion
}
