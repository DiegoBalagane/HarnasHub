#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics.MetricTestSupport;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Metrics 1, 2, 3, 6, 7 and 9, each on both sides.</summary>
public class CombatMetricsTests
{
	#region Public Methods

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Opening_duel_counts_for_winner_and_round_for_everyone(bool onT)
	{
		var result = Calculate(Timeline(onT, [Kill(1, 3, 10, onT, opening: true)]));

		AssertCounts(Metric(result, 1, PlayerMetricId.OpeningSuccess, Ours(onT)), 1, 1);
		AssertCounts(Metric(result, 1, PlayerMetricId.OpeningInvolvement, Ours(onT)), 1, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.OpeningSuccess, Ours(onT)), 0, 0);
		AssertCounts(Metric(result, 2, PlayerMetricId.OpeningInvolvement, Ours(onT)), 0, 1);
	}

	[Theory]
	[InlineData(true, 14f, 1)]
	[InlineData(false, 14f, 1)]
	[InlineData(true, 16f, 0)]
	public void Death_is_traded_only_within_the_window(bool onT, float avengedAt, int traded)
	{
		var result = Calculate(Timeline(onT, [Kill(3, 1, 10, onT), Kill(2, 3, avengedAt, onT)]));

		AssertCounts(Metric(result, 1, PlayerMetricId.TradedDeaths, Ours(onT)), traded, 1);
		AssertCounts(Metric(result, 1, PlayerMetricId.Kast, Ours(onT)), traded, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.Kast, Ours(onT)), 1, 1);
	}

	[Theory]
	[InlineData(true, 30f, 1)]
	[InlineData(false, 30f, 1)]
	[InlineData(true, 31f, 0)]
	public void Early_death_is_within_thirty_seconds(bool onT, float seconds, int early)
	{
		var result = Calculate(Timeline(onT, [Kill(3, 1, seconds, onT)]));

		AssertCounts(Metric(result, 1, PlayerMetricId.EarlyDeaths, Ours(onT)), early, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.EarlyDeaths, Ours(onT)), 0, 1);
	}

	[Theory]
	[InlineData(true, MapSide.T, 1)]
	[InlineData(false, MapSide.CT, 1)]
	[InlineData(true, MapSide.CT, 0)]
	public void Clutch_is_reported_by_size(bool onT, MapSide winner, int won)
	{
		var result = Calculate(Timeline(onT, [Kill(3, 2, 10, onT)], winner: winner));

		AssertCounts(Metric(result, 1, PlayerMetricId.Clutches, Ours(onT), "1v2"), won, 1);
		AssertCounts(Metric(result, 1, PlayerMetricId.Clutches, Ours(onT), "1v1"), 0, 0);
		AssertCounts(Metric(result, 1, PlayerMetricId.Clutches, Ours(onT), "1v3+"), 0, 0);
	}

	#endregion
}
