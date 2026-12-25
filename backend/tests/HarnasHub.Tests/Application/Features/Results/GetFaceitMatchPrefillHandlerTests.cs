using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Results.GetFaceitMatchPrefill;
using HarnasHub.Tests.Common;

namespace HarnasHub.Tests.Application.Features.Results;

public class GetFaceitMatchPrefillHandlerTests
{
	private const string MatchId = "1-8da435dc-78fc-42f1-85ca-02f3e4d02a7e";
	private const string Room = "https://www.faceit.com/pl/cs2/room/" + MatchId;

	private static TestFaceitClient Client()
	{
		var client = new TestFaceitClient();
		client.Matches[MatchId] = new FaceitMatchInfo(MatchId,
		[
			new FaceitFactionInfo("f1", "team_Alpha", [new FaceitPlayerRef("p1", "alpha", "76561198000000001", 10)]),
			new FaceitFactionInfo("f2", "team_Bravo", [new FaceitPlayerRef("p2", "bravo", "76561198000000002", 10)])
		]);
		return client;
	}

	private static GetFaceitMatchPrefillHandler Handler(TestFaceitClient client) =>
		new(client, TestFaceitLookup.Create(TestApplicationDbContext.Create(), client));

	[Fact]
	public async Task Handle_RoomLink_TellsWhichDemoTeamEachFactionWas()
	{
		var result = await Handler(Client()).Handle(
			new GetFaceitMatchPrefillQuery(Room, ["76561198000000001"], ["76561198000000002"]), CancellationToken.None);

		Assert.Equal(["A", "B"], result.Value.Factions.Select(f => f.DemoTeam));
	}

	[Theory]
	[InlineData("matchmaking", true)]
	[InlineData("championship", false)]
	[InlineData(null, false)]
	public async Task Handle_CompetitionType_MarksPublicQueueMatches(string? competitionType, bool expected)
	{
		var client = Client();
		client.Matches[MatchId] = client.Matches[MatchId] with { CompetitionType = competitionType };

		var result = await Handler(client).Handle(new GetFaceitMatchPrefillQuery(Room, [], []), CancellationToken.None);

		Assert.Equal(expected, result.Value.IsMatchmaking);
	}

	[Fact]
	public async Task Handle_UnknownRoom_ReturnsNotFound()
	{
		var result = await Handler(new TestFaceitClient()).Handle(
			new GetFaceitMatchPrefillQuery(Room, [], []), CancellationToken.None);

		Assert.True(result.IsError);
	}
}
