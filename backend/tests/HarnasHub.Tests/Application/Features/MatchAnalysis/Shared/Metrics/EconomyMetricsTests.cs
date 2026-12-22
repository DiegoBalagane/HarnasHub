#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics.MetricTestSupport;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Metrics 17 to 19.</summary>
public class EconomyMetricsTests
{
	#region Public Methods

	[Theory]
	[InlineData(true, 4500, 1)]
	[InlineData(false, 4500, 1)]
	[InlineData(true, 1500, 0)]
	public void Balance_counts_only_in_full_buy_rounds(bool onT, int equipment, int rounds)
	{
		// Round 2: round 1 is a pistol round and never a full buy.
		var timeline = Timeline(onT, [Kill(1, 3, 10, onT, round: 2), Kill(1, 4, 20, onT, round: 2)]) with
		{
			Rounds = [MatchTimelineFactory.Round(2, MapSide.T, onT)],
			Economy = [MatchTimelineFactory.Economy(2, equipment, 800, onT)]
		};

		var result = Calculate(timeline);

		AssertCounts(Metric(result, 1, PlayerMetricId.FullBuyDifferential, Ours(onT)), 2 * rounds, rounds);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Awp_balance_counts_only_awp_rounds(bool onT)
	{
		var economy = MatchTimelineFactory.Economy(1, 6000, 800, onT);
		economy = economy with { Players = economy.Players.Select(p => p.SteamId64 == 1 ? p with { PrimaryWeapon = "awp" } : p).ToList() };

		var result = Calculate(Timeline(onT, [Kill(3, 1, 10, onT)]) with { Economy = [economy] });

		AssertCounts(Metric(result, 1, PlayerMetricId.AwpDifferential, Ours(onT)), -1, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.AwpDifferential, Ours(onT)), 0, 0);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Damage_is_summed_per_side(bool onT)
	{
		var timeline = Timeline(onT, [Kill(1, 3, 10, onT)]) with { Damage = [new DemoRoundDamage(1, 1, 87)] };

		var result = Calculate(timeline);

		AssertCounts(Metric(result, 1, PlayerMetricId.Adr, Ours(onT)), 87, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.Adr, Ours(onT)), 0, 1);
	}

	#endregion
}
