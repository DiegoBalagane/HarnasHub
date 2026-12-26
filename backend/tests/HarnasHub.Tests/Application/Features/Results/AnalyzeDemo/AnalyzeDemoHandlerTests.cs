using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Results.AnalyzeDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Results.AnalyzeDemo;

public class AnalyzeDemoHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_say_the_demo_version_is_unsupported()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = Handler(dbContext, new TestDemoParser(throwOnParse: new UnsupportedDemoVersionException(14197, new InvalidOperationException())));

		var result = await handler.Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.Equal(DemoErrors.UnsupportedVersion.Code, result.FirstError.Code);
	}

	[Fact]
	public async Task Should_reject_a_demo_the_parser_cannot_read()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = Handler(dbContext, new TestDemoParser(throwOnParse: new InvalidDataException("corrupt")));

		var result = await handler.Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Equal("Results.InvalidDemoFile", result.FirstError.Code);
	}

	[Fact]
	public async Task Should_reject_a_demo_with_no_resolvable_rounds()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var parsed = new DemoParseResult(0, null, [], []);
		var handler = Handler(dbContext, new TestDemoParser(parsed));

		var result = await handler.Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Equal("Results.InvalidDemoFile", result.FirstError.Code);
	}

	[Fact]
	public async Task Should_score_each_team_split_independently_of_a_halftime_side_swap()
	{
		await using var dbContext = TestApplicationDbContext.Create();

		// Team A (1001-1005) plays T for the first three rounds, then CT for the last three — two wins each half.
		var parsed = ParseResult(MapName.Mirage,
		[
			Player(1001, "alpha-1"), Player(1002, "alpha-2"), Player(2001, "bravo-1"), Player(2002, "bravo-2"),
			Round(MapSide.T, [1001, 1002], [2001, 2002]),
			Round(MapSide.T, [1001, 1002], [2001, 2002]),
			Round(MapSide.CT, [1001, 1002], [2001, 2002]),
			Round(MapSide.CT, [2001, 2002], [1001, 1002]),
			Round(MapSide.CT, [2001, 2002], [1001, 1002]),
			Round(MapSide.T, [2001, 2002], [1001, 1002])
		]);
		var handler = Handler(dbContext, new TestDemoParser(parsed));

		var result = await handler.Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal("Mirage", result.Value.MapName);
		Assert.Equal(6, result.Value.RoundsPlayed);

		// Team A: T wins in rounds 1-3 (2 of 3), CT wins in rounds 4-6 (2 of 3) -> 4-2.
		Assert.Equal(4, result.Value.TeamA.OurScore);
		Assert.Equal(2, result.Value.TeamA.OpponentScore);
		Assert.Contains("alpha-1", result.Value.TeamA.PlayerNames);

		// Team B is the exact mirror.
		Assert.Equal(2, result.Value.TeamB.OurScore);
		Assert.Equal(4, result.Value.TeamB.OpponentScore);
		Assert.Contains("bravo-1", result.Value.TeamB.PlayerNames);
	}

	[Fact]
	public async Task Should_suggest_whichever_team_split_overlaps_the_roster()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		await AddRosterMemberAsync(dbContext, "2001");

		var parsed = ParseResult(MapName.Mirage,
		[
			Player(1001, "alpha-1"), Player(2001, "bravo-1"),
			Round(MapSide.T, [1001], [2001])
		]);
		var handler = Handler(dbContext, new TestDemoParser(parsed));

		var result = await handler.Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal("B", result.Value.SuggestedTeam);
	}

	[Fact]
	public async Task Should_suggest_nothing_when_the_roster_has_no_steam_id_set()
	{
		await using var dbContext = TestApplicationDbContext.Create();

		var parsed = ParseResult(MapName.Mirage,
		[
			Player(1001, "alpha-1"), Player(2001, "bravo-1"),
			Round(MapSide.T, [1001], [2001])
		]);
		var handler = Handler(dbContext, new TestDemoParser(parsed));

		var result = await handler.Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Null(result.Value.SuggestedTeam);
	}

	[Fact]
	public async Task Should_park_the_full_timeline_under_a_pending_key()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var parsed = ParseResult(MapName.Mirage, [Player(1001, "alpha-1"), Player(2001, "bravo-1"), Round(MapSide.T, [1001], [2001])]);
		var timeline = new DemoTimeline("de_mirage", MapName.Mirage, true, parsed,
			[new DemoTimelineRound(1, 0f, 15f, 60f, MapSide.T, DemoRoundEndReason.Elimination, [1001], [2001], null, null)], []);
		var parser = new TestDemoParser(parsed, timeline: timeline);
		var storage = new TestFileStorage();

		var result = await Handler(dbContext, parser, storage).Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.Equal(DemoParseOptions.MatchAnalysis, parser.LastOptions);
		Assert.True(MatchTimelineStorage.IsPendingKey(result.Value.PendingTimelineKey));
		Assert.True(storage.Objects.ContainsKey(result.Value.PendingTimelineKey!));
	}

	[Fact]
	public async Task Should_still_preview_when_the_timeline_cannot_be_parked()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var parsed = ParseResult(MapName.Mirage, [Player(1001, "alpha-1"), Player(2001, "bravo-1"), Round(MapSide.T, [1001], [2001])]);
		var timeline = new DemoTimeline("de_mirage", MapName.Mirage, true, parsed,
			[new DemoTimelineRound(1, 0f, 15f, 60f, MapSide.T, DemoRoundEndReason.Elimination, [1001], [2001], null, null)], []);
		var storage = new TestFileStorage { ThrowOnUpload = new IOException("bucket down") };

		var result = await Handler(dbContext, new TestDemoParser(parsed, timeline: timeline), storage).Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Null(result.Value.PendingTimelineKey);
		Assert.Contains("bez odtwarzacza", result.Value.TimelineNote);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Should_pass_on_that_the_recording_stops_before_the_end(bool incomplete)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var parsed = ParseResult(MapName.Mirage, [Player(1001, "alpha-1"), Player(2001, "bravo-1"), Round(MapSide.T, [1001], [2001])])
			with
		{ IsIncomplete = incomplete };

		var result = await Handler(dbContext, new TestDemoParser(parsed)).Handle(new AnalyzeDemoCommand(Stream.Null), CancellationToken.None);

		Assert.Equal(incomplete, result.Value.IsIncomplete);
	}

	#endregion

	#region Private Methods

	private static AnalyzeDemoHandler Handler(IApplicationDbContext dbContext, TestDemoParser demoParser, TestFileStorage? fileStorage = null) =>
		new(demoParser, dbContext, fileStorage ?? new TestFileStorage(isConfigured: false), TestFaceitLookup.Create(dbContext), NullLogger<AnalyzeDemoHandler>.Instance);

	private static DemoParseResult ParseResult(MapName? mapName, params object[] playersAndRounds)
	{
		var players = playersAndRounds.OfType<DemoPlayerStats>().ToList();
		var rounds = playersAndRounds.OfType<DemoRoundResult>().ToList();
		return new DemoParseResult(rounds.Count, mapName, players, rounds);
	}

	private static DemoPlayerStats Player(long steamId64, string name) =>
		new(steamId64, name, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, new Dictionary<int, int> { [2] = 0, [3] = 0, [4] = 0, [5] = 0 }, []);

	private static DemoRoundResult Round(MapSide winnerSide, IReadOnlyList<long> terrorists, IReadOnlyList<long> counterTerrorists) =>
		new(winnerSide, terrorists, counterTerrorists);

	private static async Task AddRosterMemberAsync(IApplicationDbContext dbContext, string steamId64)
	{
		dbContext.Users.Add(new User
		{
			Id = Guid.NewGuid(),
			DiscordId = "1",
			DisplayName = "Kacper",
			AccessLevel = AccessLevel.Player,
			SteamId64 = steamId64,
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);
	}

	#endregion
}
