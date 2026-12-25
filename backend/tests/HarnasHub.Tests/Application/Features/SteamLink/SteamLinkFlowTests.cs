using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.UnlinkOwnSteam;
using HarnasHub.Application.Features.SteamLink.CompleteSteamLink;
using HarnasHub.Application.Features.SteamLink.StartSteamLink;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HarnasHub.Tests.Application.Features.SteamLink;

public class SteamLinkFlowTests
{
	#region Private Fields

	private const string SteamId = "76561198012345678";
	private const string OtherId = "76561198000000001";
	private readonly Guid _userId = Guid.NewGuid();
	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly FakeSteam _steam = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_link_once_and_refuse_the_same_response_again()
	{
		await AddUserAsync(_userId);
		await StartAsync();

		var first = await CompleteAsync();
		var second = await CompleteAsync();

		Assert.False(first.IsError);
		Assert.True(second.IsError);
		Assert.Equal(1, _steam.Confirmations);
		var user = _db.Users.Single();
		Assert.Equal(SteamId, user.SteamId64);
		Assert.NotNull(user.SteamLinkedAtUtc);
		Assert.Empty(_db.SteamLinkAttempts);
	}

	[Fact]
	public async Task Should_keep_only_the_latest_attempt()
	{
		await AddUserAsync(_userId);

		await StartAsync();
		await StartAsync();

		Assert.Single(_db.SteamLinkAttempts);
	}

	[Theory]
	[InlineData(SteamVerification.Rejected)]
	[InlineData(SteamVerification.Unavailable)]
	public async Task Should_save_nothing_when_steam_does_not_confirm(SteamVerification answer)
	{
		await AddUserAsync(_userId);
		await StartAsync();
		_steam.Answer = answer;

		var result = await CompleteAsync();

		Assert.True(result.IsError);
		Assert.Null(_db.Users.Single().SteamId64);
		Assert.Empty(_db.SteamLinkAttempts);
	}

	[Fact]
	public async Task Should_refuse_an_account_somebody_else_holds()
	{
		await AddUserAsync(_userId);
		await AddUserAsync(Guid.NewGuid(), SteamId);
		await StartAsync();

		var result = await CompleteAsync();

		Assert.Equal("Roster.SteamAccountTaken", result.FirstError.Code);
		Assert.Null(_db.Users.Single(u => u.Id == _userId).SteamId64);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, true)]
	public async Task Should_remember_a_manual_number_on_unlink_only_when_the_player_says_it_was_theirs(bool wasTheirs, bool remembered)
	{
		await AddUserAsync(_userId, OtherId);

		await new UnlinkOwnSteamHandler(_db, new TestCurrentUserService(_userId), new TestRealtimeNotifier())
			.Handle(new UnlinkOwnSteamCommand(wasTheirs), CancellationToken.None);

		var user = _db.Users.Single();
		Assert.Null(user.SteamId64);
		Assert.Equal(remembered, user.PreviousSteamIds.Contains(OtherId));
	}

	[Fact]
	public void Should_always_remember_a_confirmed_number()
	{
		var user = new User { SteamId64 = OtherId, SteamLinkedAtUtc = DateTime.UtcNow };

		user.ChangeSteamId(SteamId, null);
		user.ChangeSteamId(null, null);

		Assert.Equal([OtherId], user.PreviousSteamIds);
	}


	[Fact]
	public async Task Should_say_so_when_linking_is_not_configured()
	{
		await AddUserAsync(_userId);
		_steam.IsConfigured = false;

		var result = await new StartSteamLinkHandler(_db, new TestCurrentUserService(_userId), _steam, new FakeStates())
			.Handle(new StartSteamLinkCommand(), CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Empty(_db.SteamLinkAttempts);
	}

	[Fact]
	public async Task Should_keep_the_attempt_and_not_ask_steam_for_a_state_of_somebody_else()
	{
		await AddUserAsync(_userId);
		await StartAsync();

		var result = await CompleteAsync("foreign");

		Assert.True(result.IsError);
		Assert.Equal(0, _steam.Confirmations);
		Assert.Equal("hash", Assert.Single(_db.SteamLinkAttempts).NonceHash);
	}

	[Theory]
	[InlineData(SteamId)]
	[InlineData(OtherId)]
	public async Task Should_let_a_player_link_again(string current)
	{
		await AddUserAsync(_userId, current);
		await StartAsync();

		var result = await CompleteAsync();

		Assert.False(result.IsError);
		Assert.Equal(SteamId, _db.Users.Single().SteamId64);
	}

	[Fact]
	public async Task Should_succeed_when_unlinking_twice()
	{
		await AddUserAsync(_userId, OtherId);
		var handler = new UnlinkOwnSteamHandler(_db, new TestCurrentUserService(_userId), new TestRealtimeNotifier());

		await handler.Handle(new UnlinkOwnSteamCommand(false), CancellationToken.None);
		var second = await handler.Handle(new UnlinkOwnSteamCommand(false), CancellationToken.None);

		Assert.False(second.IsError);
	}

	#endregion

	#region Private Methods

	private async Task AddUserAsync(Guid id, string? steamId = null)
	{
		_db.Users.Add(new User { Id = id, DiscordId = id.ToString(), DisplayName = "Player", SteamId64 = steamId });
		await _db.SaveChangesAsync(CancellationToken.None);
	}

	private Task StartAsync() =>
		new StartSteamLinkHandler(_db, new TestCurrentUserService(_userId), _steam, new FakeStates())
			.Handle(new StartSteamLinkCommand(), CancellationToken.None);

	private Task<ErrorOr.ErrorOr<HarnasHub.Application.Features.Roster.Shared.TeamMemberDto>> CompleteAsync(string state = "state") =>
		new CompleteSteamLinkHandler(
				_db, new TestCurrentUserService(_userId), _steam, new FakeStates(), new TestRealtimeNotifier(),
				TimeProvider.System, NullLogger<CompleteSteamLinkHandler>.Instance)
			.Handle(new CompleteSteamLinkCommand(state, new Dictionary<string, string> { ["openid.mode"] = "id_res" }), CancellationToken.None);

	private sealed class FakeStates : ISteamLinkStateProtector
	{
		public SteamLinkState Create(Guid userId) => new("state", "hash", DateTime.UtcNow.AddMinutes(10));

		public string? ReadNonceHash(string state, Guid userId) => state == "state" ? "hash" : null;
	}

	private sealed class FakeSteam : ISteamOpenIdClient
	{
		public SteamVerification Answer { get; set; } = SteamVerification.Confirmed;
		public int Confirmations { get; private set; }
		public bool IsConfigured { get; set; } = true;

		public string BuildAuthorizationUrl(string state) => "https://steamcommunity.com/openid/login?x";

		public string? ValidateAssertion(IReadOnlyDictionary<string, string> parameters, string state) => SteamId;

		public Task<SteamVerification> ConfirmAsync(IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
		{
			Confirmations++;
			return Task.FromResult(Answer);
		}
	}

	#endregion
}
