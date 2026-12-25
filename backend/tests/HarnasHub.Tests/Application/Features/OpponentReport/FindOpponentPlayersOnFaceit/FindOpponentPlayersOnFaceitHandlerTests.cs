#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.FindOpponentPlayersOnFaceit;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.FindOpponentPlayersOnFaceit;

public class FindOpponentPlayersOnFaceitHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_report_found_and_missing_accounts_and_cache_the_found_ones()
	{
		await using var dbContext = await SeededAsync(11, 12);
		var faceit = new TestFaceitClient();
		faceit.PlayersBySteamId["11"] = new FaceitPlayerInfo("f11", "nick11", "11", 2100, 9);

		var result = await Handle(dbContext, faceit);

		Assert.True(result.Value.Complete);
		var found = result.Value.Players.Single(p => p.SteamId64 == "11");
		Assert.Equal(("Found", "nick11", 2100), (found.Status, found.Nickname, found.Elo));
		Assert.Equal("NotFound", result.Value.Players.Single(p => p.SteamId64 == "12").Status);
		Assert.Equal("11", Assert.Single(dbContext.FaceitPlayers).SteamId64);
		Assert.Empty(dbContext.OpponentFaceitLinks);
	}

	[Fact]
	public async Task Should_not_ask_faceit_about_a_fresh_cached_profile()
	{
		await using var dbContext = await SeededAsync(11);
		dbContext.FaceitPlayers.Add(new FaceitPlayer { Id = "f11", Nickname = "cached", SteamId64 = "11", UpdatedAtUtc = DateTime.UtcNow });
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var faceit = new TestFaceitClient { ThrowOnCall = new HttpRequestException("down") };

		var result = await Handle(dbContext, faceit);

		Assert.True(result.Value.Complete);
		Assert.Equal("cached", Assert.Single(result.Value.Players).Nickname);
	}

	[Fact]
	public async Task Should_keep_earlier_results_and_mark_the_rest_failed_when_faceit_breaks()
	{
		await using var dbContext = await SeededAsync(11, 12, 13);
		dbContext.FaceitPlayers.Add(new FaceitPlayer { Id = "f11", Nickname = "cached", SteamId64 = "11", UpdatedAtUtc = DateTime.UtcNow });
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await Handle(dbContext, new TestFaceitClient { ThrowOnCall = new HttpRequestException("down") });

		Assert.False(result.Value.Complete);
		Assert.Equal(["Found", "Failed", "Failed"], result.Value.Players.Select(p => p.Status));
	}

	[Fact]
	public async Task Should_refuse_without_an_api_key()
	{
		await using var dbContext = await SeededAsync(11);

		var result = await Handle(dbContext, new TestFaceitClient(isConfigured: false));

		Assert.Equal(OpponentReportErrors.FaceitNotConfigured.Code, result.FirstError.Code);
	}

	[Theory]
	[InlineData("Team X", true)]
	[InlineData(" ", false)]
	public void Should_require_a_name(string name, bool valid)
	{
		var validation = new FindOpponentPlayersOnFaceitCommandValidator().Validate(new FindOpponentPlayersOnFaceitCommand(name));

		Assert.Equal(valid, validation.IsValid);
	}

	#endregion

	#region Private Methods

	/// <summary>One uploaded demo whose opponent players are <paramref name="steamIds"/>, the first with the most rounds.</summary>
	private static async Task<TestApplicationDbContext> SeededAsync(params long[] steamIds)
	{
		var dbContext = TestApplicationDbContext.Create();
		var players = steamIds.Select((id, i) => new OpponentPlayerFacts(id, $"p{id}", 20 - i, 0, 0, 0, 0, 0, 0));
		dbContext.OpponentDemoAnalyses.Add(OpponentDemoRows.Row(Facts([TRound(2, MapArea.A, 50f)], players)));
		await dbContext.SaveChangesAsync(CancellationToken.None);
		return dbContext;
	}

	private static Task<ErrorOr.ErrorOr<OpponentFaceitLookupDto>> Handle(TestApplicationDbContext dbContext, TestFaceitClient faceit) =>
		new FindOpponentPlayersOnFaceitHandler(dbContext, new TestFileStorage(), faceit, NullLogger<FindOpponentPlayersOnFaceitHandler>.Instance)
			.Handle(new FindOpponentPlayersOnFaceitCommand("Team X"), CancellationToken.None);

	#endregion
}
