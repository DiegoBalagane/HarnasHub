#region Usings

using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Tendencies;

public class OpponentDemoDeduplicatorTests
{
	#region Public Methods

	[Fact]
	public void Should_keep_the_first_of_two_copies_of_the_same_game()
	{
		var first = Item([true, false, true]);
		var second = Item([true, false, true]);

		var marked = OpponentDemoDeduplicator.Mark([first, second]);

		Assert.Equal(OpponentSourceStatus.Included, marked[0].Status);
		Assert.Equal(OpponentSourceStatus.Duplicate, marked[1].Status);
		Assert.Null(marked[1].Facts);
	}

	[Fact]
	public void Should_keep_two_different_games_of_the_same_teams()
	{
		var marked = OpponentDemoDeduplicator.Mark([Item([true, false, true]), Item([true, true, true])]);

		Assert.All(marked, i => Assert.Equal(OpponentSourceStatus.Included, i.Status));
	}

	[Fact]
	public void Should_keep_games_with_a_different_opponent_lineup()
	{
		var marked = OpponentDemoDeduplicator.Mark([Item([true]), Item([true], firstPlayer: 100)]);

		Assert.All(marked, i => Assert.Equal(OpponentSourceStatus.Included, i.Status));
	}

	#endregion

	#region Private Methods

	private static OpponentFactsItem Item(bool[] wins, long firstPlayer = 11)
	{
		var players = Enumerable.Range(0, 5).Select(i => new OpponentPlayerFacts(firstPlayer + i, "p", wins.Length, 0, 0, 0, 0, 0, 0));
		var facts = Facts(wins.Select((won, i) => TRound(i + 1, MapArea.A, 50f, won)), players);

		return new OpponentFactsItem(
			OpponentSourceKind.Upload, Guid.NewGuid(), MapName.Mirage, null, wins.Length, null, null, OpponentSourceStatus.Included, facts);
	}

	#endregion
}
