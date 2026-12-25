using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.OpponentReport.Shared;

public class FaceitMatchQueriesTests
{
	[Fact]
	public async Task Should_load_only_the_games_of_the_team_or_the_players_inside_the_window()
	{
		await using var db = TestApplicationDbContext.Create();
		var now = new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc);
		db.FaceitMatches.AddRange(
			Game("team", now.AddDays(-1), faction: "t1"),
			Game("player", now.AddDays(-2), players: ["p1"]),
			Game("unrelated", now.AddDays(-2), players: ["x"]),
			Game("old", now.AddDays(-90), faction: "t1"));
		await db.SaveChangesAsync(CancellationToken.None);

		var games = await FaceitMatchQueries.LoadRelevantAsync(
			db, now.AddDays(-30), "t1", ["p1"], new HashSet<string>(), now, CancellationToken.None);

		Assert.Equal(["player", "team"], games.Select(g => g.FaceitMatchId).Order());
	}

	private static FaceitMatch Game(string id, DateTime playedAt, string? faction = null, List<string>? players = null) => new()
	{
		Id = Guid.NewGuid(),
		FaceitMatchId = id,
		PlayedAtUtc = playedAt,
		Team1FactionId = faction,
		Team2PlayerIds = players ?? []
	};
}
