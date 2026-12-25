#region Usings

using HarnasHub.Application.Features.OpponentReport.Tendencies;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Tendencies;

public class EconomyTendencyAggregatorTests
{
	#region Public Methods

	[Fact]
	public void Should_count_wins_per_buy_type_across_demos_and_what_follows_a_lost_pistol()
	{
		var demo = Facts(
		[
			TRound(1, MapArea.A, 50f, won: false, buy: "Pistol"),
			TRound(2, MapArea.A, 50f, won: true, buy: "Force"),
			TRound(3, MapArea.A, 50f, won: false, buy: "Full"),
			TRound(4, MapArea.A, 50f, won: true, buy: null)
		]);

		var economy = EconomyTendencyAggregator.Aggregate([demo, demo]);

		Assert.Equal(new BuyOutcomeDto("Force", 2, 2), economy.Buys.Single(b => b.Buy == "Force"));
		Assert.Equal(new BuyOutcomeDto("Full", 2, 0), economy.Buys.Single(b => b.Buy == "Full"));
		Assert.Equal(2, economy.LostPistols);
		Assert.Equal("Force", Assert.Single(economy.AfterLostPistolBuys).Label);
		Assert.Equal(2, economy.Demos);
	}

	#endregion
}
