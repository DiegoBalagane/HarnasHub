#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics.MetricTestSupport;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Metrics 4, 5 and 12, which depend on where players stood.</summary>
public class PositionMetricsTests
{
	#region Public Methods

	[Theory]
	[InlineData(true, 500f, 1)]
	[InlineData(false, 500f, 1)]
	[InlineData(true, 900f, 0)]
	public void Teammate_in_radius_has_a_trade_opportunity(bool onT, float mateX, int close)
	{
		var timeline = Timeline(onT, [Kill(3, 1, 10, onT, at: At(0)), Kill(2, 3, 12, onT)]) with { Positions = [Track(2, mateX)] };

		var result = Calculate(timeline);

		AssertCounts(Metric(result, 2, PlayerMetricId.TradeOpportunitiesUsed, Ours(onT)), close, close);
		AssertCounts(Metric(result, 1, PlayerMetricId.IsolatedDeaths, Ours(onT)), 1 - close, 1);
	}

	[Fact]
	public void Height_difference_makes_a_death_isolated()
	{
		var timeline = Timeline(true, [Kill(3, 1, 10, true, at: At(0, z: 400))]) with { Positions = [Track(2, 0)] };

		AssertCounts(Metric(Calculate(timeline), 1, PlayerMetricId.IsolatedDeaths, MapSide.T), 1, 1);
	}

	[Fact]
	public void Death_is_skipped_when_a_living_teammate_has_no_position()
	{
		var timeline = Timeline(true, [Kill(3, 1, 10, true, at: At(0))]) with { Positions = [Track(3, 0)] };

		AssertCounts(Metric(Calculate(timeline), 1, PlayerMetricId.IsolatedDeaths, MapSide.T), 0, 0);
	}

	[Fact]
	public void Without_position_tracks_the_metrics_are_not_collected()
	{
		var result = Calculate(Timeline(true, [Kill(3, 1, 10, true, at: At(0))]));

		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 1, PlayerMetricId.IsolatedDeaths, MapSide.T).Status);
		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 2, PlayerMetricId.TradeOpportunitiesUsed, MapSide.T).Status);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Deaths_are_counted_per_zone(bool onT)
	{
		var result = Calculate(Timeline(onT, [Kill(3, 1, 10, onT, at: At(0))]));

		var metric = Metric(result, 1, PlayerMetricId.RepeatedDeathZone, Ours(onT), "Mirage");
		Assert.Equal(1, metric.SampleSize);
		Assert.Equal(metric.ZoneCounts?.Values.Max() ?? 0, metric.Numerator);
		Assert.Null(metric.Value);
	}

	[Theory]
	[InlineData(MapName.Dust2)]
	[InlineData(MapName.Inferno)]
	public void Zone_metric_is_off_on_maps_with_unconfirmed_calibration(MapName map)
	{
		var timeline = Timeline(true, [Kill(3, 1, 10, true, at: At(0))]) with { MapName = map };

		var metric = Metric(Calculate(timeline), 1, PlayerMetricId.RepeatedDeathZone, MapSide.T, map.ToString());

		Assert.Equal(PlayerMetricStatus.NotCollected, metric.Status);
	}

	#endregion
}
