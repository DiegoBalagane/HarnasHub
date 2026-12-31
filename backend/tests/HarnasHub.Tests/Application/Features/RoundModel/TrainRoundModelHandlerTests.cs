#region Usings

using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Application.Features.RoundModel.TrainRoundModel;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class TrainRoundModelHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Handle_RefusesWithoutEnoughData()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		dbContext.TrainingDemos.Add(TrainingTimelines.Demo(1));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await Handle(dbContext, new TestFileStorage());

		Assert.Equal("RoundModel.NotEnoughData", result.FirstError.Code);
		Assert.Empty(dbContext.RoundModelVersions);
	}

	[Fact]
	public async Task Handle_StoresAFailedVersionAndContinuesTheNewestSplit()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedAsync(dbContext, storage, 100);

		var first = await Handle(dbContext, storage);
		var version = await dbContext.RoundModelVersions.SingleAsync();
		var split = DataSplit.FromJson(version.SplitJson);
		// An older version with an empty split is active: it must not be the one continued from.
		dbContext.RoundModelVersions.Add(new RoundModelVersion
		{
			Id = Guid.NewGuid(),
			Number = 0,
			IsActive = true,
			SplitJson = DataSplit.Empty.ToJson(),
			EvaluationJson = "{}"
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var tested = split.Entries.First(e => e.IsTest).MatchKey;
		(await dbContext.TrainingDemos.SingleAsync(d => d.GameSignature == tested)).PlayedAtUtc =
			new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var second = await Handle(dbContext, storage);

		// Two rounds a match are far too few to pass, but the version is kept with the reasons.
		Assert.False(first.Value.Passed);
		Assert.Equal((1, 100, 200), (version.Number, version.MatchCount, version.RoundCount));
		Assert.NotNull(version.ModelJson);
		Assert.Contains(ActiveRoundModel.ReadEvaluation(version.EvaluationJson)!.Criteria, c => c.Status == GateStatus.Failed);
		Assert.Equal(2, second.Value.Number);
		var newest = await dbContext.RoundModelVersions.SingleAsync(v => v.Number == 2);
		Assert.Equal(split.Entries, DataSplit.FromJson(newest.SplitJson).Entries);
	}

	[Fact]
	public async Task Handle_ChecksOnOurMatchesWithoutLearningFromThemAndSkipsUnreadableDemos()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedAsync(dbContext, storage, 100);
		var match = new MatchResult
		{
			Id = Guid.NewGuid(),
			Opponent = "Rivals",
			PlayedAtUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
		};
		dbContext.MatchResults.Add(match);
		dbContext.MatchDemoAnalyses.Add(new MatchDemoAnalysis
		{
			Id = Guid.NewGuid(),
			MatchResultId = match.Id,
			ObjectKey = "matches/own",
			ParserVersion = 5,
			RoundsCount = 2
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);
		await TrainingTimelines.StoreAsync(storage, "matches/own", TrainingTimelines.Game(variant: 40));
		storage.Objects["training/demos/3.json.gz"] = [1, 2, 3];

		var result = await Handle(dbContext, storage);

		Assert.Equal(1, result.Value.SkippedMatches);
		var version = await dbContext.RoundModelVersions.SingleAsync();
		// 100 pro demos, one of them unreadable; our match only checks the model.
		Assert.Equal((99, 0), (version.MatchCount, version.OwnMatchCount));
		Assert.Equal(1, ActiveRoundModel.ReadEvaluation(version.EvaluationJson)!.TestOwnMatches);
	}

	[Fact]
	public async Task Handle_SavesNothingWhenTooManyMatchesCannotBeRead()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedAsync(dbContext, storage, 100);
		for (var i = 1; i <= 6; i++)
		{
			storage.Objects[$"training/demos/{i}.json.gz"] = [1, 2, 3];
		}

		var result = await Handle(dbContext, storage);

		Assert.Equal("RoundModel.TooManyUnreadable", result.FirstError.Code);
		Assert.Empty(dbContext.RoundModelVersions);
	}

	[Fact]
	public async Task Handle_StopsOnADamagedSplitInsteadOfStartingOver()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedAsync(dbContext, storage, 100);
		dbContext.RoundModelVersions.Add(new RoundModelVersion { Id = Guid.NewGuid(), Number = 1, SplitJson = "{}", EvaluationJson = "{}" });
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await Handle(dbContext, storage);

		Assert.Equal("RoundModel.DamagedSplit", result.FirstError.Code);
		Assert.Equal(1, await dbContext.RoundModelVersions.CountAsync());
	}

	#endregion

	#region Private Methods

	private static async Task SeedAsync(TestApplicationDbContext dbContext, TestFileStorage storage, int demos)
	{
		for (var i = 1; i <= demos; i++)
		{
			var demo = TrainingTimelines.Demo(i);
			dbContext.TrainingDemos.Add(demo);
			await TrainingTimelines.StoreAsync(storage, demo.TimelineObjectKey, TrainingTimelines.Game(variant: i % 30));
		}

		await dbContext.SaveChangesAsync(CancellationToken.None);
	}

	private static async Task<ErrorOr.ErrorOr<TrainRoundModelResultDto>> Handle(TestApplicationDbContext dbContext, TestFileStorage storage) =>
		await new TrainRoundModelHandler(
				dbContext, storage, new TestCurrentUserService(Guid.NewGuid(), "Manager"), new TestJobProgress(),
				NullLogger<TrainRoundModelHandler>.Instance)
			.Handle(new TrainRoundModelCommand(), CancellationToken.None);

	#endregion
}
