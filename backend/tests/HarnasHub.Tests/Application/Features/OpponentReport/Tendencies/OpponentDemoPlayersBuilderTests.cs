#region Usings

using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Tendencies;

public class OpponentDemoPlayersBuilderTests
{
	#region Public Methods

	[Fact]
	public void Should_sum_players_across_demos_without_our_roster_or_unknown_ids()
	{
		var played = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);
		var items = new[]
		{
			Item(OpponentSourceKind.Match, MapName.Mirage, played,
				new(11, "a", 2, 1, 1, 0, 0, 0, 0), new(21, "ours", 2, 0, 0, 0, 0, 0, 0), new(0, "bot", 2, 0, 0, 0, 0, 0, 0)),
			Item(OpponentSourceKind.Upload, MapName.Ancient, null,
				new(11, "a", 3, 2, 0, 1, 1, 1, 1), new(12, "b", 1, 0, 0, 0, 0, 0, 0))
		};
		var faceit = new Dictionary<long, FaceitPlayerDto> { [11] = new("f11", "nick", 2000, 9) };

		var players = OpponentDemoPlayersBuilder.Build(items, new HashSet<long> { 21 }, faceit);

		Assert.Equal(["11", "12"], players.Select(p => p.SteamId64));
		var first = players[0];
		Assert.Equal((5, 2, 1, 3, 2, 1), (first.Rounds, first.Demos, first.MatchesAgainstUs, first.Kills, first.OpeningDuels, first.OpeningWins));
		Assert.Equal(["Ancient", "Mirage"], first.Maps);
		Assert.Equal(played, first.LastSeenAtUtc);
		Assert.Equal("nick", first.Faceit!.Nickname);
		Assert.Null(players[1].Faceit);
	}

	#endregion

	#region Private Methods

	private static OpponentFactsItem Item(OpponentSourceKind kind, MapName map, DateTime? playedAt, params OpponentPlayerFacts[] players) =>
		new(kind, Guid.NewGuid(), map, playedAt, 5, null, null, OpponentSourceStatus.Included, Facts([], players));

	#endregion
}
