#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class TacticRankerTests
{
	#region Public Methods

	[Fact]
	public void Mining_returns_only_closed_sets()
	{
		IReadOnlySet<int>[] rows =
			[new HashSet<int> { 1, 2, 3 }, new HashSet<int> { 1, 2, 3 }, new HashSet<int> { 1, 2 }, new HashSet<int> { 4 }];

		var sets = ClosedSetMiner.Mine(rows, minRows: 2, minItems: 2);

		Assert.Equal(["1,2,3:0,1", "1,2:0,1,2"],
			sets.Select(s => $"{string.Join(',', s.Items)}:{string.Join(',', s.Rows)}").Order(StringComparer.Ordinal));
		Assert.Empty(ClosedSetMiner.Mine(rows, minRows: 5, minItems: 1));
	}

	[Fact]
	public void A_repeated_winning_set_becomes_one_tactic_with_positions()
	{
		var tactic = Assert.Single(Rank(Rounds(8, grenades: 3, positions: 4)));

		Assert.Equal(3, tactic.Nades.Count);
		Assert.Equal(4, tactic.Positions.Count);
		Assert.Equal((8, 4), (tactic.Rounds, tactic.Series));
		Assert.Equal(1d, tactic.WinRate);
		Assert.Equal(0.5, tactic.ExpectedWinRate);
		Assert.Equal("A", tactic.MainSite);
		Assert.Equal(0d, tactic.PlantShare);
		Assert.Equal(EconomyType.FullBuy, tactic.Economy);
	}

	[Theory]
	[InlineData(7, 3)]
	[InlineData(8, 2)]
	public void Too_few_rounds_or_grenades_give_no_tactic(int rounds, int grenades) =>
		Assert.Empty(Rank(Rounds(rounds, grenades, positions: 4)));

	[Theory]
	[InlineData(2, 0)]
	[InlineData(3, 1)]
	public void A_counter_terrorist_setup_needs_three_positions(int positions, int tactics)
	{
		var result = Rank(Rounds(8, grenades: 2, positions), MapSide.CT);

		Assert.Equal(tactics, result.Count);
		Assert.All(result, t => Assert.Null(t.MainSite));
		Assert.All(result, t => Assert.Null(t.PlantShare));
	}

	[Fact]
	public void At_most_five_positions_are_reported() =>
		Assert.Equal(5, Assert.Single(Rank(Rounds(8, grenades: 3, positions: 7))).Positions.Count);

	[Theory]
	[InlineData(BuyType.Full, BuyType.Eco, EconomyType.AntiEco)]
	[InlineData(BuyType.Eco, BuyType.Full, EconomyType.Eco)]
	[InlineData(BuyType.Force, BuyType.Full, EconomyType.ForceBuy)]
	public void The_economy_follows_the_buys(BuyType ours, BuyType theirs, EconomyType expected) =>
		Assert.Equal(expected, Assert.Single(Rank(Rounds(8, 3, 4, ours, theirs))).Economy);

	#endregion

	#region Private Methods

	private static List<SideRound> Rounds(
		int count, int grenades, int positions, BuyType buy = BuyType.Full, BuyType enemy = BuyType.Full)
	{
		var throws = Enumerable.Range(0, grenades).Select(i => Throw(i * 1000f, id: i)).ToList();
		var spots = Enumerable.Range(0, positions).Select(i => At(i * 1000f, 5000f)).ToList();

		return Enumerable.Range(0, count)
			.Select(i => Round(i + 2, true, i % 4, throws, new PlayWindow(Even, buy, enemy, throws, spots), "A"))
			.ToList();
	}

	private static List<BestTacticDto> Rank(List<SideRound> rounds, MapSide side = MapSide.T) =>
		TacticRanker.Rank(rounds, EvenOdds, MapName.Mirage, side, PlaySource.Pro, 10);

	#endregion
}
