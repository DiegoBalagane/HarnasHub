#region Usings

using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.AttachDemoToResult;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.AttachDemoToResult;

public class AttachDemoToResultHandlerTests
{
	#region Private Fields

	private const string DemoKey = "demos/0123456789abcdef0123456789abcdef";

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_say_the_demo_version_is_unsupported_and_still_delete_it()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		var result = await Handler(dbContext, storage, new TestDemoParser(throwOnParse: new UnsupportedDemoVersionException(14197, new InvalidOperationException())))
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		Assert.Equal(DemoErrors.UnsupportedVersion.Code, result.FirstError.Code);
		Assert.Contains(DemoKey, storage.DeletedKeys);
	}

	[Fact]
	public async Task Should_store_the_timeline_and_delete_the_demo()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result(ourScore: 1, opponentScore: 0);
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();
		var parser = new TestDemoParser(timeline: MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T)]));

		var result = await Handler(dbContext, storage, parser).Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.True(result.Value.OurTeamResolved);
		Assert.Equal(1, result.Value.RoundsCount);
		Assert.Contains(DemoKey, storage.DeletedKeys);
		Assert.True(storage.Objects.ContainsKey(MatchTimelineStorage.MatchKey(match.Id)));
		Assert.Equal(DemoParseOptions.MatchAnalysis, parser.LastOptions);

		var analysis = await dbContext.MatchDemoAnalyses.SingleAsync();
		Assert.Equal(DemoTimelineFactory.TeamA, analysis.OurTeamSteamIds);
		Assert.Equal(DemoTimelineSerializer.CurrentParserVersion, analysis.ParserVersion);
	}

	[Fact]
	public async Task Should_refresh_only_death_positions_of_existing_stat_rows()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		var user = new User { Id = Guid.NewGuid(), DiscordId = "d", DisplayName = "Me", SteamId64 = "7" };
		dbContext.MatchResults.Add(match);
		dbContext.Users.Add(user);
		dbContext.PlayerMatchStats.Add(new PlayerMatchStat { Id = Guid.NewGuid(), MatchResultId = match.Id, UserId = user.Id, Kills = 21, DeathPositionsJson = "[]", CreatedAtUtc = DateTime.UtcNow });
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var timeline = MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T)]) with
		{
			Stats = new DemoParseResult(1, null, [DeathPositionRefresherTests.Player(7, "Me", (0.3f, 0.4f))], [])
		};

		await Handler(dbContext, new TestFileStorage(), new TestDemoParser(timeline: timeline))
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		var stat = await dbContext.PlayerMatchStats.SingleAsync();
		Assert.Contains("0.3", stat.DeathPositionsJson);
		Assert.Equal(21, stat.Kills);
	}

	[Fact]
	public async Task Should_replace_an_existing_timeline_instead_of_adding_a_second_row()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();
		var parser = new TestDemoParser(timeline: MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T)]));

		await Handler(dbContext, storage, parser).Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);
		await Handler(dbContext, storage, parser).Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		Assert.Equal(1, await dbContext.MatchDemoAnalyses.CountAsync());
	}

	[Fact]
	public async Task Should_reject_an_unreadable_demo_and_still_delete_it()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		var result = await Handler(dbContext, storage, new TestDemoParser(throwOnParse: new InvalidDataException()))
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		Assert.Equal("Results.InvalidDemoFile", result.FirstError.Code);
		Assert.Contains(DemoKey, storage.DeletedKeys);
		Assert.Empty(dbContext.MatchDemoAnalyses);
	}

	[Fact]
	public async Task Should_return_not_found_for_an_unknown_match()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();

		var result = await Handler(dbContext, storage, new TestDemoParser())
			.Handle(new AttachDemoToResultCommand(Guid.NewGuid(), DemoKey), CancellationToken.None);

		Assert.Equal("Results.MatchNotFound", result.FirstError.Code);
		Assert.Contains(DemoKey, storage.DeletedKeys);
	}

	[Fact]
	public async Task Should_report_a_save_failure()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage { ThrowOnUpload = new IOException("bucket down") };
		var parser = new TestDemoParser(timeline: MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T)]));

		var result = await Handler(dbContext, storage, parser).Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		Assert.Equal("MatchAnalysis.TimelineSaveFailed", result.FirstError.Code);
	}

	[Fact]
	public async Task Should_import_stats_and_report_the_demo_score_and_map()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result(ourScore: 0, opponentScore: 999);
		dbContext.MatchResults.Add(match);
		dbContext.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "d", DisplayName = "Me", SteamId64 = "1" });
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var parser = new TestDemoParser(timeline: WithStats(kills: 3));

		var result = await Handler(dbContext, new TestFileStorage(), parser)
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		Assert.Equal(2, result.Value.ImportedStats);
		Assert.Equal(1, result.Value.DemoOurScore);
		Assert.Equal(0, result.Value.DemoOpponentScore);
		Assert.Equal("Mirage", result.Value.DemoMapName);
		Assert.Equal(2, await dbContext.PlayerMatchStats.CountAsync(s => s.Kills == 3));
	}

	[Fact]
	public async Task Should_rewrite_the_imported_rows_when_the_demo_is_replaced()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		dbContext.MatchResults.Add(match);
		dbContext.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "d", DisplayName = "Me", SteamId64 = "1" });
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		await Handler(dbContext, storage, new TestDemoParser(timeline: WithStats(kills: 3)))
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);
		await Handler(dbContext, storage, new TestDemoParser(timeline: WithStats(kills: 7)))
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey), CancellationToken.None);

		var rows = await dbContext.PlayerMatchStats.ToListAsync();
		Assert.Equal(2, rows.Count);
		Assert.All(rows, row => Assert.Equal(7, row.Kills));
	}

	[Fact]
	public async Task Should_warn_that_the_same_game_is_already_logged_under_another_match()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var first = MatchTimelineFactory.Result();
		var second = MatchTimelineFactory.Result(opponentScore: 5);
		dbContext.MatchResults.AddRange(first, second);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();
		var parser = new TestDemoParser(timeline: WithStats(kills: 3));

		var original = await Handler(dbContext, storage, parser)
			.Handle(new AttachDemoToResultCommand(first.Id, DemoKey), CancellationToken.None);
		var replaced = await Handler(dbContext, storage, parser)
			.Handle(new AttachDemoToResultCommand(first.Id, DemoKey), CancellationToken.None);
		var copy = await Handler(dbContext, storage, parser)
			.Handle(new AttachDemoToResultCommand(second.Id, DemoKey), CancellationToken.None);

		Assert.Null(original.Value.DuplicateOf);
		Assert.Null(replaced.Value.DuplicateOf);
		Assert.Equal(first.Id, copy.Value.DuplicateOf?.MatchResultId);
		Assert.Equal(2, await dbContext.MatchDemoAnalyses.CountAsync());
	}

	[Theory]
	[InlineData(false, 0)]
	[InlineData(true, 1)]
	public async Task Should_save_an_incomplete_demo_only_with_consent(bool allow, int stored)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = MatchTimelineFactory.Result();
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var timeline = WithStats(kills: 1);
		timeline = timeline with { Stats = timeline.Stats! with { IsIncomplete = true } };

		var result = await Handler(dbContext, new TestFileStorage(), new TestDemoParser(timeline: timeline))
			.Handle(new AttachDemoToResultCommand(match.Id, DemoKey, allow), CancellationToken.None);

		Assert.Equal(!allow, result.Value.NeedsConfirmation);
		Assert.Equal(stored, await dbContext.MatchDemoAnalyses.CountAsync());
	}

	[Theory]
	[InlineData(DemoKey, true)]
	[InlineData("matches/x/timeline.json.gz", false)]
	[InlineData("demos/../secret", false)]
	[InlineData("", false)]
	public void Should_only_accept_presigned_demo_keys(string key, bool valid)
	{
		var validation = new AttachDemoToResultCommandValidator().Validate(new AttachDemoToResultCommand(Guid.NewGuid(), key));

		Assert.Equal(valid, validation.IsValid);
	}

	#endregion

	#region Private Methods

	// Team A (1, 2) wins the only round; every player of it has the given kill count.
	private static DemoTimeline WithStats(int kills)
	{
		var players = DemoTimelineFactory.TeamA
			.Select(id => new DemoPlayerStats(id, $"p{id}", kills, 0, 0, 0, 100, 0, 0, 1, 0, 0, new Dictionary<int, int>(), []))
			.ToList();
		var rounds = new List<DemoRoundResult> { new(MapSide.T, DemoTimelineFactory.TeamA, DemoTimelineFactory.TeamB) };
		return MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T)]) with
		{
			Stats = new DemoParseResult(1, MapName.Mirage, players, rounds)
		};
	}

	private static AttachDemoToResultHandler Handler(TestApplicationDbContext dbContext, TestFileStorage storage, TestDemoParser parser) =>
		new(dbContext, storage, parser, new TestRealtimeNotifier(), TestTeamNotifications.Create(dbContext, storage), NullLogger<AttachDemoToResultHandler>.Instance);

	#endregion
}
