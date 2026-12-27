#region Usings

using HarnasHub.Application.Abstractions;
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
	[InlineData(5, 2, true)]
	[InlineData(4, 2, false)]
	[InlineData(5, 1, false)]
	public void Our_grenades_need_fewer_rounds_but_two_matches(int rounds, int matches, bool listed)
	{
		var nades = Rank(
			[.. Rounds(rounds, matches, won: true, 0f), .. Rounds(10, 3, won: false, 2000f, 100)], PlaySource.Own);

		Assert.Equal(listed ? 1 : 0, nades.Count);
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
			[Throw(i % 2 == 0 ? 0f : 100f, id: 1), Throw(i % 2 == 0 ? 0f : 100f, second: 12f, id: 2)]));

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
		Assert.Empty(NadeRanker.Rank([.. Rounds(10, 3, true, 0f)], EvenOdds, MapName.Mirage, MapSide.T, PlaySource.Pro, 0));

	#endregion

	#region Private Methods

	private static List<HarnasHub.Application.Features.BestPlays.Shared.BestNadeDto> Rank(
		List<SideRound> rounds, PlaySource source = PlaySource.Pro) =>
		NadeRanker.Rank(rounds, EvenOdds, MapName.Mirage, MapSide.T, source, 20);

	#endregion
}
