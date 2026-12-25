using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Auth;

public class SteamLinkStateProtectorTests
{
	#region Private Fields

	private readonly Guid _userId = Guid.NewGuid();
	private readonly MovableClock _clock = new();

	#endregion

	#region Public Methods

	[Fact]
	public void Should_read_the_nonce_hash_back_for_the_same_user_only()
	{
		var protector = Create();
		var state = protector.Create(_userId);

		Assert.Equal(state.NonceHash, protector.ReadNonceHash(state.State, _userId));
		Assert.Null(protector.ReadNonceHash(state.State, Guid.NewGuid()));
	}

	[Fact]
	public void Should_issue_a_state_that_is_not_a_session_token()
	{
		var state = Create().Create(_userId).State;

		Assert.False(new JsonWebTokenHandler().CanReadToken(state));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(45)]
	[InlineData(95)]
	public void Should_reject_a_changed_character(int index)
	{
		var protector = Create();
		var chars = protector.Create(_userId).State.ToCharArray();
		chars[index] = chars[index] == 'A' ? 'B' : 'A';

		Assert.Null(protector.ReadNonceHash(new string(chars), _userId));
	}

	[Theory]
	[InlineData("")]
	[InlineData("abc")]
	public void Should_reject_a_value_of_the_wrong_shape(string state) =>
		Assert.Null(Create().ReadNonceHash(state, _userId));

	[Fact]
	public void Should_expire_after_ten_minutes()
	{
		var protector = Create();
		var state = protector.Create(_userId);

		_clock.Now += TimeSpan.FromMinutes(9);
		Assert.NotNull(protector.ReadNonceHash(state.State, _userId));

		_clock.Now += TimeSpan.FromMinutes(1);
		Assert.Null(protector.ReadNonceHash(state.State, _userId));
	}

	#endregion

	#region Private Methods

	private SteamLinkStateProtector Create() =>
		new(Options.Create(new JwtSettings { Secret = "test-secret-test-secret-test-secret" }), _clock);

	private sealed class MovableClock : TimeProvider
	{
		public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

		public override DateTimeOffset GetUtcNow() => Now;
	}

	#endregion
}
