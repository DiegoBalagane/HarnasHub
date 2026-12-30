#region Usings

using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class ThrowRelevanceTests
{
	#region Public Methods

	[Theory]
	[InlineData(1000f, 0d, true)]
	[InlineData(1500f, 0d, false)]
	[InlineData(1500f, 0.4, true)]
	public void A_smoke_counts_near_the_target_or_when_repeated(float landX, double share, bool kept) =>
		Assert.Equal(kept, Judge(Throw(landX), share));

	[Theory]
	[InlineData(1, 0, 0d, 0d, true)]
	[InlineData(1, 2, 0d, 0d, false)]
	[InlineData(0, 0, 0d, 0d, false)]
	[InlineData(0, 0, 0.5, 0.5, true)]
	[InlineData(0, 0, 0.5, 0.3, false)]
	public void A_flash_has_to_blind_rivals(int enemies, int mates, double share, double blinded, bool kept) =>
		Assert.Equal(kept, Judge(Throw(0f, type: GrenadeType.Flash, enemies: enemies, mates: mates), share, blinded));

	[Fact]
	public void A_flash_followed_by_a_kill_counts() =>
		Assert.True(Judge(Throw(0f, type: GrenadeType.Flash, enemies: 0, mates: 1) with { FlashKillerId = 3 }));

	[Theory]
	[InlineData(20, 0d, true)]
	[InlineData(19, 0d, false)]
	[InlineData(null, 0d, false)]
	[InlineData(0, 0.4, true)]
	[InlineData(null, 0.4, true)]
	public void A_fire_has_to_hurt_or_repeat(int? damage, double share, bool kept) =>
		Assert.Equal(kept, Judge(Throw(0f, type: GrenadeType.Molotov, damage: damage), share));

	[Theory]
	[InlineData(250f, true)]
	[InlineData(300f, false)]
	public void A_fire_on_the_bomb_counts(float landX, bool kept) =>
		Assert.Equal(kept, ThrowRelevance.Judge(
			Throw(landX, type: GrenadeType.Molotov, damage: 0), new ThrowContext(90f, [SiteA], SiteA, null)).Keep);

	[Theory]
	[InlineData(30, 0d, 0d, true)]
	[InlineData(29, 0d, 0d, false)]
	[InlineData(0, 0.5, 20d, true)]
	[InlineData(0, 0.5, 10d, false)]
	[InlineData(null, 0.5, 0d, true)]
	public void An_he_has_to_hurt(int? damage, double share, double average, bool kept) =>
		Assert.Equal(kept, Judge(Throw(0f, type: GrenadeType.Frag, damage: damage), share, damage: average));

	[Theory]
	[InlineData(0, false)]
	[InlineData(1, true)]
	public void A_grenade_at_the_feet_counts_only_when_it_blinded_somebody(int enemies, bool kept) =>
		Assert.Equal(kept, Judge(Throw(0f, type: GrenadeType.Flash, enemies: enemies) with { From = At(300f) }, share: 1d, blinded: 1d));

	[Fact]
	public void A_smoke_opening_after_the_round_does_nothing() => Assert.False(Judge(Throw(0f, second: 89f)));

	#endregion

	#region Private Methods

	private static bool Judge(PlayThrow thrown, double share = 0d, double blinded = 0d, double damage = 0d) =>
		ThrowRelevance.Judge(thrown, new ThrowContext(90f, [SiteA], null, new ThrowRepetition(share, blinded, damage))).Keep;

	#endregion
}
