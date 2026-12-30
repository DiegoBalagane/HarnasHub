#region Usings

using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class NadeRankerTests
{
	#region Public Methods

	[Theory]
	[InlineData(10, 3, true)]
	[InlineData(9, 3, false)]
	[InlineData(10, 2, false)]
	public void Pro_grenades_need_enough_rounds_and_series(int rounds, int series, bool listed)
	{
		var nades = Rank([.. Rounds(rounds, series, won: true, 0f), .. Rounds(10, 3, won: false, 2000f, 100)]);

		Assert.Equal(listed ? 1 : 0, nades.Count);
	}

	[Theory]
	[InlineData(6, true)]
	[InlineData(5, false)]
	public void Most_throws_have_to_use_the_same_lineup(int same, bool listed)
	{
		var winners = Enumerable.Range(1, 10).Select(i => Round(i, true, i % 3,
			[Throw(0f, lineup: i <= same ? Lineup : Lineup with { Yaw = 90f + (i * 15f) })]));

		Assert.Equal(listed ? 1 : 0, Rank([.. winners, .. Losers()]).Count);
	}

	[Fact]
	public void A_grenade_nobody_can_repeat_is_not_listed()
	{
		var winners = Enumerable.Range(1, 10).Select(i => Round(i, true, i % 3, [Throw(0f)]));

		Assert.Empty(Rank([.. winners, .. Losers()]));
	}

	[Theory]
	[InlineData(GrenadeType.Flash, 0f, 4, 0, true)]
	[InlineData(GrenadeType.Flash, 0f, 3, 0, false)]
	[InlineData(GrenadeType.Frag, 0f, 0, 20, true)]
	[InlineData(GrenadeType.Frag, 0f, 0, 19, false)]
	[InlineData(GrenadeType.Molotov, 0f, 0, 0, true)]
	[InlineData(GrenadeType.Molotov, 2500f, 0, 10, true)]
	[InlineData(GrenadeType.Molotov, 2500f, 0, 9, false)]
	public void Everything_but_a_smoke_has_to_work(GrenadeType type, float landX, int blindedInTen, int damage, bool listed)
	{
		var winners = Enumerable.Range(1, 10).Select(i => Round(i, true, i % 3,
			[Throw(landX, type: type, lineup: Lineup, damage: damage, enemies: i <= blindedInTen ? 1 : 0)]));

		Assert.Equal(listed ? 1 : 0, Rank([.. winners, .. Losers()]).Count);
	}

	[Fact]
	public void The_title_says_from_where_to_where_and_the_purpose_what_for()
	{
		var nade = Assert.Single(Rank([.. Rounds(10, 3, won: true, 0f), .. Losers()]));

		Assert.Equal("Dymna: rejon A → rejon A", nade.Title);
		Assert.Equal("Zasłania rejon A na czas wejścia na A.", nade.Purpose);
		Assert.NotNull(nade.Lineup);
	}

	[Fact]
	public void Only_grenades_better_than_their_phase_are_listed()
	{
		var nade = Assert.Single(Rank([.. Rounds(10, 3, won: true, 0f), .. Rounds(10, 3, won: false, 2000f, 100)]));

		Assert.Equal(1, nade.Id);
		Assert.Equal((10, 3), (nade.Rounds, nade.Series));
		Assert.Equal(1d, nade.WinRate);
		Assert.Equal(0.5, nade.ExpectedWinRate);
		// Each throw changes the chance by +0.5 and the phase mean is zero.
		Assert.Equal(0.5, nade.ChanceChange.Value, 6);
		Assert.Null(nade.ChanceChange.Low);
		Assert.Null(nade.Damage);
		Assert.Equal(EvidenceLevel.Preliminary, nade.Evidence);
	}

	[Fact]
	public void Nearby_landings_form_one_spot_and_count_once_a_round()
	{
		var winners = Enumerable.Range(1, 10).Select(i => Round(i, true, i % 3,
			[
				Throw(i % 2 == 0 ? 0f : 100f, id: 1, lineup: Lineup), Throw(i % 2 == 0 ? 0f : 100f, second: 12f, id: 2, lineup: Lineup)
			]));

		var nade = Assert.Single(Rank([.. winners, .. Rounds(10, 3, won: false, 2000f, 100)]));

		Assert.Equal(10, nade.Rounds);
		Assert.Equal(10f, nade.MedianSecond);
	}

	[Fact]
	public void Far_landings_stay_separate()
	{
		var nades = Rank(
		[
			.. Rounds(10, 3, won: true, 0f), .. Rounds(10, 3, won: true, 400f, 50), .. Rounds(20, 3, won: false, 2000f, 100)
		]);

		Assert.Equal(2, nades.Count);
	}

	[Fact]
	public void A_wide_sample_gets_an_interval_and_is_confirmed()
	{
		var nade = Assert.Single(Rank([.. Rounds(30, 5, won: true, 0f), .. Rounds(30, 5, won: false, 2000f, 100)]));

		Assert.True(nade.ChanceChange.Low > 0d);
		Assert.NotNull(nade.ChanceChange.High);
		Assert.Equal(EvidenceLevel.Confirmed, nade.Evidence);
	}

	[Fact]
	public void Nothing_is_ranked_for_a_zero_count() =>
		Assert.Empty(NadeRanker.Rank([.. Rounds(10, 3, true, 0f)], Layout, EvenOdds, MapSide.T, 0));

	#endregion

	#region Private Methods

	private static IEnumerable<SideRound> Losers() => Rounds(10, 3, won: false, 2000f, 100);

	private static List<BestNadeDto> Rank(List<SideRound> rounds) => NadeRanker.Rank(rounds, Layout, EvenOdds, MapSide.T, 20);

	#endregion
}
