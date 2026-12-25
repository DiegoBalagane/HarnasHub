using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.FindFaceitNickname;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Roster.FindFaceitNickname;

public class FindFaceitNicknameHandlerTests
{
	#region Private Fields

	private const string SteamId = "76561198012345678";
	private readonly Guid _userId = Guid.NewGuid();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_propose_the_nickname_without_saving_it()
	{
		await using var db = await SeedAsync(SteamId);
		var faceit = new TestFaceitClient();
		faceit.PlayersBySteamId[SteamId] = new FaceitPlayerInfo("p1", "ace", SteamId, 2000, 10);

		var result = await Handler(db, faceit).Handle(new FindFaceitNicknameQuery(_userId), CancellationToken.None);

		Assert.Equal("ace", result.Value.Nickname);
		Assert.Null(db.Users.Single().FaceitNickname);
	}

	[Theory]
	[InlineData(null, "Roster.NoSteamAccount")]
	[InlineData(SteamId, "Roster.FaceitAccountNotFound")]
	public async Task Should_say_why_there_is_nothing_to_propose(string? steamId, string code)
	{
		await using var db = await SeedAsync(steamId);

		var result = await Handler(db, new TestFaceitClient()).Handle(new FindFaceitNicknameQuery(_userId), CancellationToken.None);

		Assert.Equal(code, result.FirstError.Code);
	}

	[Fact]
	public async Task Should_report_faceit_being_down()
	{
		await using var db = await SeedAsync(SteamId);
		var faceit = new TestFaceitClient { ThrowOnCall = new HttpRequestException() };

		var result = await Handler(db, faceit).Handle(new FindFaceitNicknameQuery(_userId), CancellationToken.None);

		Assert.True(result.IsError);
	}

	#endregion

	#region Private Methods

	private static FindFaceitNicknameHandler Handler(TestApplicationDbContext db, TestFaceitClient faceit) =>
		new(db, faceit, NullLogger<FindFaceitNicknameHandler>.Instance);

	private async Task<TestApplicationDbContext> SeedAsync(string? steamId)
	{
		var db = TestApplicationDbContext.Create();
		db.Users.Add(new User { Id = _userId, DiscordId = "1", DisplayName = "Player", SteamId64 = steamId });
		await db.SaveChangesAsync(CancellationToken.None);
		return db;
	}

	#endregion
}
