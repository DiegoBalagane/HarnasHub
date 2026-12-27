#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class AnalyzeTrainingDemoHandlerTests
{
	#region Private Fields

	private const string Key = "demos/0123456789abcdef0123456789abcdef";

	#endregion

	#region Public Methods

	[Fact]
	public async Task Handle_StoresAnAnonymousTimelineApartFromTeamDataAndDeletesTheDemo()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = Uploaded("file one");
		var parser = new TestDemoParser(timeline: TrainingTimelines.Game());

		var result = await Handle(dbContext, storage, parser);

		Assert.False(result.IsError);
		var demo = await dbContext.TrainingDemos.SingleAsync();
		Assert.Equal(demo.Id, result.Value.Demo!.Id);
		Assert.Equal(2, demo.RoundsCount);
		Assert.Equal(DemoParseOptions.MatchAnalysis, parser.LastOptions);
		Assert.Equal(2, storage.Objects.Count);
		Assert.Contains(demo.TimelineObjectKey, storage.Objects.Keys);
		Assert.Contains(StoragePlayerKeyProvider.ObjectKey, storage.Objects.Keys);
		Assert.StartsWith("training/demos/", demo.TimelineObjectKey);
		Assert.Contains(Key, storage.DeletedKeys);
		Assert.Empty(dbContext.MatchResults);
		Assert.Empty(dbContext.MatchDemoAnalyses);
		Assert.Empty(dbContext.PlayerMatchStats);
		Assert.Empty(dbContext.OpponentDemoAnalyses);
	}

	[Theory]
	[InlineData(" navi-vs-faze-m1.dem ", "navi-vs-faze-m1.dem")]
	[InlineData("  ", null)]
	[InlineData(null, null)]
	public async Task Handle_KeepsTheNameOfTheUploadedFile(string? fileName, string? expected)
	{
		await using var dbContext = TestApplicationDbContext.Create();

		var result = await Handle(
			dbContext, Uploaded("file one"), new TestDemoParser(timeline: TrainingTimelines.Game()), fileName: fileName);

		Assert.Equal(expected, result.Value.Demo!.FileName);
		Assert.Equal(expected, (await dbContext.TrainingDemos.SingleAsync()).FileName);
	}

	[Theory]
	[InlineData(true, AnalyzeTrainingDemoHandler.Incomplete)]
	[InlineData(false, null)]
	public async Task Handle_AddsATruncatedDemoWithAWarning(bool incomplete, string? warning)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var timeline = TrainingTimelines.Game() with
		{
			Stats = new DemoParseResult(2, MapName.Mirage, [], []) { IsIncomplete = incomplete }
		};

		var result = await Handle(dbContext, Uploaded("file one"), new TestDemoParser(timeline: timeline));

		Assert.Equal(warning, result.Value.Warning);
		Assert.Equal(1, await dbContext.TrainingDemos.CountAsync());
	}

	[Fact]
	public async Task Handle_RejectsTheSameFileAndTheSameGameFromAnotherFile()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var parser = new TestDemoParser(timeline: TrainingTimelines.Game());
		await Handle(dbContext, Uploaded("file one"), parser);

		var sameFile = await Handle(dbContext, Uploaded("file one"), parser);
		var storage = Uploaded("file two");
		var sameGame = await Handle(dbContext, storage, parser);

		Assert.Equal(AnalyzeTrainingDemoHandler.SameFile, sameFile.Value.DuplicateReason);
		Assert.Equal(AnalyzeTrainingDemoHandler.SameGame, sameGame.Value.DuplicateReason);
		Assert.Equal(1, await dbContext.TrainingDemos.CountAsync());
		Assert.Empty(storage.Objects);
	}

	[Fact]
	public async Task Handle_TheLoserOfARaceLeavesNoFileBehind()
	{
		var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
			.UseInMemoryDatabase($"race-{Guid.NewGuid()}").Options;
		await using var dbContext = new RacingDbContext(options);
		var storage = Uploaded("file one");

		var benchmarkLock = new TestProBenchmarkLock();
		var result = await Handle(dbContext, storage, new TestDemoParser(timeline: TrainingTimelines.Game()), benchmarkLock);

		Assert.Equal((1, 0, 1), (benchmarkLock.Acquired, benchmarkLock.Committed, benchmarkLock.Released));
		Assert.Equal(AnalyzeTrainingDemoHandler.SameFile, result.Value.DuplicateReason);
		Assert.Equal([StoragePlayerKeyProvider.ObjectKey], storage.Objects.Keys);
	}

	[Fact]
	public async Task Handle_DeletesTheDemoWhenItCannotBeUsed()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var withoutPositions = TrainingTimelines.Game() with { Positions = [] };
		var failures = new (IDemoParser Parser, string Code)[]
		{
			(new TestDemoParser(timeline: withoutPositions), "RoundModel.NoUsableRounds"),
			(new TestDemoParser(), "RoundModel.InvalidDemoFile"),
			(new TestDemoParser(throwOnParse: new InvalidDataException()), "RoundModel.InvalidDemoFile"),
			(new TestDemoParser(throwOnParse: new UnsupportedDemoVersionException(1, new Exception())), "Demos.UnsupportedVersion")
		};

		foreach (var (parser, code) in failures)
		{
			var storage = Uploaded("broken");

			var result = await Handle(dbContext, storage, parser);

			Assert.Equal(code, result.FirstError.Code);
			Assert.Empty(storage.Objects);
		}

		Assert.Empty(dbContext.TrainingDemos);
	}

	[Fact]
	public async Task Handle_ReportsAFailedUploadAndKeepsNothing()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = Uploaded("file one");
		storage.ThrowOnUpload = new IOException("storage down");

		var result = await Handle(dbContext, storage, new TestDemoParser(timeline: TrainingTimelines.Game()));

		Assert.Equal("RoundModel.SaveFailed", result.FirstError.Code);
		Assert.Empty(dbContext.TrainingDemos);
		Assert.Empty(storage.Objects);
	}

	[Theory]
	[InlineData("secrets/other", "2026-05-01T00:00:00Z", "HLTV")]
	[InlineData(Key, "2019-05-01T00:00:00Z", "HLTV")]
	[InlineData(Key, "2099-05-01T00:00:00Z", "HLTV")]
	[InlineData(Key, "2026-05-01T00:00:00Z", "")]
	public void Validator_RejectsBadInput(string key, string date, string source)
	{
		var command = new AnalyzeTrainingDemoCommand(key, DateTime.Parse(date).ToUniversalTime(), source);

		Assert.False(new AnalyzeTrainingDemoCommandValidator().Validate(command).IsValid);
	}

	[Fact]
	public void Validator_AcceptsAnUploadedDemo()
	{
		var command = new AnalyzeTrainingDemoCommand(Key, new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), "HLTV");

		Assert.True(new AnalyzeTrainingDemoCommandValidator().Validate(command).IsValid);
	}

	#endregion

	#region Private Methods

	private static TestFileStorage Uploaded(string content)
	{
		var storage = new TestFileStorage();
		storage.Objects[Key] = System.Text.Encoding.UTF8.GetBytes(content);
		return storage;
	}

	private static async Task<ErrorOr.ErrorOr<HarnasHub.Application.Features.RoundModel.Shared.TrainingDemoAnalysisDto>> Handle(
		IApplicationDbContext dbContext, TestFileStorage storage, IDemoParser parser, TestProBenchmarkLock? benchmarkLock = null,
		string? fileName = null) =>
		await new AnalyzeTrainingDemoHandler(
				dbContext, storage, parser, new TestCurrentUserService(Guid.NewGuid(), "Manager"),
				new StoragePlayerKeyProvider(storage, new TestPlayerKeyLock()), benchmarkLock ?? new TestProBenchmarkLock(),
				NullLogger<AnalyzeTrainingDemoHandler>.Instance)
			.Handle(
				new AnalyzeTrainingDemoCommand(Key, new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), "HLTV", fileName),
				CancellationToken.None);

	#endregion

	#region Nested Types

	// Another analysis saves the same file between the duplicate check and this save.
	private sealed class RacingDbContext(DbContextOptions<TestApplicationDbContext> options) : TestApplicationDbContext(options)
	{
		private readonly DbContextOptions<TestApplicationDbContext> _options = options;

		public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
		{
			var mine = ChangeTracker.Entries<TrainingDemo>().Single().Entity;
			await using var other = new TestApplicationDbContext(_options);
			other.TrainingDemos.Add(new TrainingDemo { Id = Guid.NewGuid(), ContentHash = mine.ContentHash });
			await other.SaveChangesAsync(cancellationToken);
			throw new DbUpdateException("duplicate key");
		}
	}

	#endregion
}
