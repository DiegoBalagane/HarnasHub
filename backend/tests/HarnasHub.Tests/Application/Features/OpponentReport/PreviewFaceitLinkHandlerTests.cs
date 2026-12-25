using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.PreviewFaceitLink;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HarnasHub.Tests.Application.Features.OpponentReport;

public class PreviewFaceitLinkHandlerTests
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

	private static PreviewFaceitLinkHandler Handler(TestFaceitClient client) =>
		new(client, TestFaceitLookup.Create(TestApplicationDbContext.Create(), client), NullLogger<PreviewFaceitLinkHandler>.Instance);

	[Fact]
	public async Task Handle_TeamLink_SuggestsTeamName()
	{
		var client = Client();
		const string teamId = "0b1c2d3e-0000-0000-0000-000000000001";
		client.Teams[teamId] = new FaceitTeamInfo(teamId, "Bravo Esports", []);

		var result = await Handler(client).Handle(
			new PreviewFaceitLinkQuery($"https://www.faceit.com/en/teams/{teamId}"), CancellationToken.None);

		Assert.Equal(["Bravo Esports"], result.Value.Names);
	}

	[Fact]
	public async Task Handle_RoomWeDidNotPlay_OffersBothFactions()
	{
		var result = await Handler(Client()).Handle(new PreviewFaceitLinkQuery(Room), CancellationToken.None);

		Assert.Equal(["team_Alpha", "team_Bravo"], result.Value.Names);
	}

	[Fact]
	public async Task Handle_Nicknames_SuggestsNothing()
	{
		var result = await Handler(Client()).Handle(new PreviewFaceitLinkQuery("alpha, bravo"), CancellationToken.None);

		Assert.Empty(result.Value.Names);
	}
}
