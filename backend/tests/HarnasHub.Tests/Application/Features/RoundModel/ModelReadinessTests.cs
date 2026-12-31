#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.GetModelReadiness;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class ModelReadinessTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Without_storage_that_is_the_first_thing_to_fix()
	{
		var dto = (await new GetModelReadinessHandler(_db, new TestFileStorage(isConfigured: false))
			.Handle(new GetModelReadinessQuery(), CancellationToken.None)).Value;

		Assert.Equal(ReadinessStage.StorageMissing, dto.Stage);
		Assert.Contains("magazyn", dto.NextStep);
	}

	[Fact]
	public async Task With_too_little_data_it_says_what_is_missing()
	{
		_db.TrainingDemos.Add(TrainingTimelines.Demo(1));
		await _db.SaveChangesAsync();

		var dto = await ReadAsync();

		Assert.Equal(ReadinessStage.CollectingData, dto.Stage);
		Assert.Equal((1, 99), (dto.Matches.Have, dto.Matches.Missing));
		Assert.Equal((20, 1980), (dto.Rounds.Have, dto.Rounds.Missing));
		Assert.Null(dto.MatchesSinceLastTraining);
		Assert.Contains("Brakuje meczów: 99, rund: 1980", dto.NextStep);
	}

	[Fact]
	public async Task Enough_data_without_a_version_is_ready_to_train_and_a_queued_job_is_training()
	{
		for (var i = 0; i < 100; i++)
		{
			_db.TrainingDemos.Add(TrainingTimelines.Demo(i));
		}

		await _db.SaveChangesAsync();
		Assert.Equal(ReadinessStage.ReadyToTrain, (await ReadAsync()).Stage);

		_db.BackgroundJobs.Add(new BackgroundJob
		{
			Id = Guid.NewGuid(),
			Kind = JobKinds.TrainRoundModel,
			Status = BackgroundJobStatus.Queued
		});
		await _db.SaveChangesAsync();

		Assert.Equal(ReadinessStage.Training, (await ReadAsync()).Stage);
	}

	[Fact]
	public async Task A_failed_version_lists_advice_until_new_data_arrives()
	{
		var criterion = new GateCriterion(GateCheck.MinimumTestMatches, GateStatus.Failed, "Za mało meczów w teście");
		_db.RoundModelVersions.Add(Version(passed: false, active: false, evaluation: Evaluation(criterion)));
		await _db.SaveChangesAsync();

		var failed = await ReadAsync();
		var demo = TrainingTimelines.Demo(1);
		demo.CreatedAtUtc = DateTime.UtcNow.AddMinutes(1);
		_db.TrainingDemos.Add(demo);
		await _db.SaveChangesAsync();
		var after = await ReadAsync();

		Assert.Equal(ReadinessStage.GateFailed, failed.Stage);
		Assert.Contains("100 meczów", Assert.Single(failed.FailedChecks).Advice);
		Assert.Equal(0, failed.MatchesSinceLastTraining);
		Assert.Equal(ReadinessStage.CollectingData, after.Stage);
		Assert.Equal(1, after.MatchesSinceLastTraining);
	}

	[Theory]
	[InlineData(true, false, ReadinessStage.ReadyToActivate)]
	[InlineData(true, true, ReadinessStage.ActiveIncompatible)]
	public async Task A_passed_version_waits_or_runs(bool passed, bool active, ReadinessStage stage)
	{
		_db.RoundModelVersions.Add(Version(passed, active, Evaluation()));
		await _db.SaveChangesAsync();

		Assert.Equal(stage, (await ReadAsync()).Stage);
	}

	[Fact]
	public async Task A_usable_active_model_is_active()
	{
		var model = RoundModelTraining.Run(
			SyntheticMatches.Create(4, rounds: 2), [], DataSplit.Empty, null, false, null, CancellationToken.None).Model!;
		var version = Version(passed: true, active: true, Evaluation());
		version.ModelJson = model.ToJson();
		_db.RoundModelVersions.Add(version);
		await _db.SaveChangesAsync();

		Assert.Equal(ReadinessStage.Active, (await ReadAsync()).Stage);
	}

	[Fact]
	public async Task Our_matches_are_counted_as_usable_or_explained()
	{
		var game = TrainingTimelines.Game();
		await AddOwnMatchAsync("ok", game, game.Rounds[0].TerroristSteamIds.ToList());
		await AddOwnMatchAsync("broken", null, []);
		await AddOwnMatchAsync("old", game, [], parserVersion: 3);

		var dto = await ReadAsync();

		Assert.Equal((1, 1), (dto.OwnMatches, dto.OwnMatchesReadyForKeyMoments));
		Assert.Equal(0, dto.Matches.Have);
		Assert.Equal(
			[TrainingDataSummary.NoPositions, TrainingDataSummary.Unreadable],
			dto.OwnMatchesUnusable.Select(u => u.Reason).Order(StringComparer.Ordinal));
	}

	[Fact]
	public async Task A_passed_version_that_saw_our_matches_is_not_offered_for_switching_on()
	{
		var version = Version(passed: true, active: false, Evaluation());
		version.OwnMatchCount = 3;
		_db.RoundModelVersions.Add(version);
		await _db.SaveChangesAsync();

		Assert.Equal(ReadinessStage.CollectingData, (await ReadAsync()).Stage);
	}

	#endregion

	#region Private Methods

	private async Task<ModelReadinessDto> ReadAsync() =>
		(await new GetModelReadinessHandler(_db, _storage).Handle(new GetModelReadinessQuery(), CancellationToken.None)).Value;

	private static string Evaluation(params GateCriterion[] criteria) => JsonSerializer.Serialize(
		new ModelEvaluation(0, 0, 0, null, null, null, null, null, null, null, null, null, [], criteria), RoundModelJson.Options);

	private static RoundModelVersion Version(bool passed, bool active, string evaluation) => new()
	{
		Id = Guid.NewGuid(),
		Number = 1,
		FeatureVersion = RoundFeatures.Version,
		EvaluationJson = evaluation,
		SplitJson = DataSplit.Empty.ToJson(),
		Passed = passed,
		IsActive = active,
		CreatedAtUtc = DateTime.UtcNow
	};

	private async Task AddOwnMatchAsync(string key, DemoTimeline? timeline, List<long> ourTeam, int? parserVersion = null)
	{
		var result = new MatchResult { Id = Guid.NewGuid(), Opponent = key, PlayedAtUtc = DateTime.UtcNow };
		if (timeline is not null)
		{
			await TrainingTimelines.StoreAsync(_storage, key, timeline);
		}

		_db.MatchResults.Add(result);
		_db.MatchDemoAnalyses.Add(new MatchDemoAnalysis
		{
			Id = Guid.NewGuid(),
			MatchResultId = result.Id,
			ObjectKey = key,
			OurTeamSteamIds = ourTeam,
			ParserVersion = parserVersion ?? HarnasHub.Application.Features.MatchAnalysis.Shared.DemoTimelineSerializer.CurrentParserVersion,
			CreatedAtUtc = DateTime.UtcNow
		});
		await _db.SaveChangesAsync();
	}

	#endregion
}
