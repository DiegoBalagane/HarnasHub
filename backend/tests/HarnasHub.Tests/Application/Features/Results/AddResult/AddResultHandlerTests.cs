using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Results.AddResult;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Results.AddResult;

public class AddResultHandlerTests
{
	#region Private Fields

	private readonly Guid _userId = Guid.NewGuid();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_persist_a_scrimmage_with_no_grouping()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = Handler(dbContext);

		var command = Command();

		var result = await handler.Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(MatchCategory.Scrimmage, result.Value.Category);
		Assert.Null(result.Value.TournamentName);
		Assert.Null(result.Value.LeagueName);
	}

	[Fact]
	public async Task Should_resolve_the_tournament_name_for_a_tournament_result()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var tournament = new Tournament { Id = Guid.NewGuid(), Name = "Blast Q1", CreatedByUserId = _userId, CreatedAtUtc = DateTime.UtcNow };
		dbContext.Tournaments.Add(tournament);
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var handler = Handler(dbContext);
		var command = Command(category: MatchCategory.Tournament, tournamentId: tournament.Id);

		var result = await handler.Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(tournament.Id, result.Value.TournamentId);
		Assert.Equal("Blast Q1", result.Value.TournamentName);

		var stored = dbContext.MatchResults.Single();
		Assert.Equal(tournament.Id, stored.TournamentId);
		Assert.Equal(MatchCategory.Tournament, stored.Category);
	}

	[Fact]
	public async Task Should_resolve_the_league_name_season_and_type_for_a_league_result()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var league = new League
		{
			Id = Guid.NewGuid(),
			Name = "ESEA",
			Season = "2026 Wiosna",
			Type = LeagueType.Division1,
			CreatedByUserId = _userId,
			CreatedAtUtc = DateTime.UtcNow
		};
		dbContext.Leagues.Add(league);
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var handler = Handler(dbContext);
		var command = Command(category: MatchCategory.League, leagueId: league.Id);

		var result = await handler.Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal("ESEA", result.Value.LeagueName);
		Assert.Equal("2026 Wiosna", result.Value.LeagueSeason);
		Assert.Equal(LeagueType.Division1, result.Value.LeagueType);
	}

	[Fact]
	public async Task Should_require_a_score_when_none_was_entered()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = Handler(dbContext);

		var result = await handler.Handle(Command(ourScore: null, opponentScore: null), CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Equal("Results.ScoreRequired", result.FirstError.Code);
		Assert.Empty(dbContext.MatchResults);
	}

	[Fact]
	public async Task Should_import_every_player_on_the_picked_team_whether_matched_or_not()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var matched = await AddRosterMemberAsync(dbContext, "76561198012345678");

		var demoPlayers = new[]
		{
			Player("76561198012345678", "kapitan", kills: 20, deaths: 10, assists: 5, headshots: 8, damage: 1500, kastRounds: 1),
			Player("111", "teammate-without-steamid", kills: 15, deaths: 12),
			Player("999", "opponent-not-on-our-team", kills: 10, deaths: 20)
		};
		var handler = Handler(dbContext);

		var result = await handler.Handle(
			Command(demoRoundsPlayed: 1, demoPlayers: demoPlayers, ourTeamSteamIds: ["76561198012345678", "111"]),
			CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(2, dbContext.PlayerMatchStats.Count());

		var connected = dbContext.PlayerMatchStats.Single(s => s.UserId == matched.Id);
		Assert.Equal(20, connected.Kills);
		Assert.Null(connected.DemoPlayerName);

		var unconnected = dbContext.PlayerMatchStats.Single(s => s.UserId == null);
		Assert.Equal("teammate-without-steamid", unconnected.DemoPlayerName);
		Assert.Equal(15, unconnected.Kills);
	}

	[Fact]
	public async Task Should_not_import_a_roster_matched_player_who_is_not_on_the_picked_team()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		await AddRosterMemberAsync(dbContext, "76561198012345678");

		var demoPlayers = new[] { Player("76561198012345678", "kapitan", kills: 20, deaths: 10) };
		var handler = Handler(dbContext);

		var result = await handler.Handle(
			Command(ourScore: 13, opponentScore: 7, demoRoundsPlayed: 1, demoPlayers: demoPlayers, ourTeamSteamIds: ["999"]),
			CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Empty(dbContext.PlayerMatchStats);
	}

	[Fact]
	public async Task Should_not_import_any_stats_when_no_team_was_picked()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var demoPlayers = new[] { Player("76561198012345678", "kapitan", kills: 20, deaths: 10) };
		var handler = Handler(dbContext);

		var result = await handler.Handle(
			Command(ourScore: 13, opponentScore: 7, demoRoundsPlayed: 1, demoPlayers: demoPlayers),
			CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Empty(dbContext.PlayerMatchStats);
	}

	[Fact]
	public async Task Should_move_the_pending_timeline_to_the_new_match()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		var pendingKey = MatchTimelineStorage.NewPendingKey();
		var timeline = MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T)]);
		await MatchTimelineStorage.SaveAsync(storage, pendingKey, timeline, DemoTimelineSerializer.CurrentParserVersion, CancellationToken.None);

		var command = Command(ourTeamSteamIds: ["3", "4"]) with { PendingTimelineKey = pendingKey };
		var result = await Handler(dbContext, storage).Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		var analysis = Assert.Single(dbContext.MatchDemoAnalyses);
		Assert.Equal(result.Value.Id, analysis.MatchResultId);
		Assert.Equal([3L, 4L], analysis.OurTeamSteamIds);
		Assert.True(storage.Objects.ContainsKey(MatchTimelineStorage.MatchKey(result.Value.Id)));
		Assert.Contains(pendingKey, storage.DeletedKeys);
		Assert.Null(result.Value.TimelineWarning);
	}

	[Fact]
	public async Task Should_still_save_the_result_when_the_pending_timeline_is_gone()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var command = Command() with { PendingTimelineKey = MatchTimelineStorage.NewPendingKey() };

		var result = await Handler(dbContext, new TestFileStorage()).Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Single(dbContext.MatchResults);
		Assert.Empty(dbContext.MatchDemoAnalyses);
		Assert.NotNull(result.Value.TimelineWarning);
	}

	[Fact]
	public async Task Should_post_the_result_to_the_match_schedule_channel_but_no_demo_review_without_a_timeline()
	{
		await using var dbContext = TestApplicationDbContext.Create();

		await Handler(dbContext).Handle(Command(), CancellationToken.None);

		var (channel, message) = Assert.Single(Discord.Sent);
		Assert.Equal(DiscordChannel.Announcements, channel);
		Assert.Contains("16:10", message);
	}

	#endregion

	#region Private Methods

	private AddResultHandler Handler(IApplicationDbContext dbContext, TestFileStorage? fileStorage = null) =>
		new(dbContext, new TestCurrentUserService(_userId), new TestRealtimeNotifier(), fileStorage ?? new TestFileStorage(), TestTeamNotifications.Create(dbContext, fileStorage, Discord), NullLogger<AddResultHandler>.Instance);

	private TestDiscordNotifier Discord { get; } = new();

	private static AddResultCommand Command(
		MatchCategory category = MatchCategory.Scrimmage,
		Guid? tournamentId = null,
		Guid? leagueId = null,
		int? ourScore = 16,
		int? opponentScore = 10,
		string? mapName = "Mirage",
		int? demoRoundsPlayed = null,
		IReadOnlyList<AnalyzedDemoPlayerDto>? demoPlayers = null,
		IReadOnlyList<string>? ourTeamSteamIds = null) =>
		new("Team X", ourScore, opponentScore, mapName, null, null, DateTime.UtcNow, category, tournamentId, leagueId, demoRoundsPlayed, demoPlayers, ourTeamSteamIds);

	private static async Task<User> AddRosterMemberAsync(IApplicationDbContext dbContext, string steamId64)
	{
		var user = new User
		{
			Id = Guid.NewGuid(),
			DiscordId = "1",
			DisplayName = "Kacper",
			AccessLevel = AccessLevel.Player,
			SteamId64 = steamId64,
			CreatedAtUtc = DateTime.UtcNow
		};
		dbContext.Users.Add(user);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		return user;
	}

	private static AnalyzedDemoPlayerDto Player(
		string steamId64,
		string name,
		int kills = 0,
		int deaths = 0,
		int assists = 0,
		int headshots = 0,
		int damage = 0,
		int entryKills = 0,
		int entryDeaths = 0,
		int kastRounds = 0,
		int utilityDamage = 0,
		int flashAssists = 0) =>
		new(steamId64, name, kills, deaths, assists, headshots, damage, entryKills, entryDeaths, kastRounds, utilityDamage, flashAssists, 0, 0, 0, 0, []);

	#endregion
}
