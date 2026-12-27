#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks;

/// <summary>When our team's match value is put next to the pro values, and which ones.</summary>
public class ProComparisonBuilderTests
{
	#region Public Methods

	[Fact]
	public void Adds_our_players_up_and_prefers_the_value_of_the_map()
	{
		var rows = Build([Ours(1, 15, 20), Ours(2, 12, 20)], [Pro(MapName.Mirage, 0.7), Pro(null, 0.6)]);

		var row = Assert.Single(rows);
		Assert.Equal((27, 40, 0.7, false), (row.OurNumerator, row.OurSample, row.ProMedian, row.AllMaps));
		Assert.Equal(27d / 40, row.OurValue, 10);
	}

	[Fact]
	public void Falls_back_to_all_maps_when_the_map_has_too_few_players()
	{
		var rows = Build([Ours(1, 30, 40)], [Pro(MapName.Mirage, null), Pro(null, 0.6)]);

		Assert.True(Assert.Single(rows).AllMaps);
	}

	[Fact]
	public void Takes_a_full_sample_before_a_small_one_and_all_maps_before_the_map_among_small_ones()
	{
		var mapFull = Pro(MapName.Mirage, 0.1);
		var allFull = Pro(null, 0.2);
		var allSmall = Pro(null, 0.3, small: true);
		var mapSmall = Pro(MapName.Mirage, 0.4, small: true);
		var otherMap = Pro(MapName.Nuke, 0.9);

		(double, bool, bool) Pick(params ProBenchmark[] values)
		{
			var row = Assert.Single(Build([Ours(1, 30, 40)], values));
			return (row.ProMedian, row.AllMaps, row.SmallSample);
		}

		Assert.Equal((0.1, false, false), Pick(mapSmall, allSmall, allFull, mapFull, otherMap));
		Assert.Equal((0.2, true, false), Pick(mapSmall, allSmall, allFull, otherMap));
		Assert.Equal((0.3, true, true), Pick(mapSmall, allSmall, otherMap));
		Assert.Equal((0.4, false, true), Pick(mapSmall, otherMap));
		Assert.Empty(Build([Ours(1, 30, 40)], [otherMap]));
	}

	[Fact]
	public void Needs_40_events_of_ours_even_when_one_player_needs_more()
	{
		Assert.Empty(Build([Ours(1, 30, 39)], [Pro(null, 0.6)]));
		Assert.Single(Build([Ours(1, 30, 40)], [Pro(null, 0.6)]));
	}

	[Fact]
	public void Needs_only_the_metric_minimum_when_it_is_below_40()
	{
		var ours = Ours(1, 5, 20, PlayerMetricId.Clutches, "1v1");
		var pro = Pro(null, 0.5, PlayerMetricId.Clutches, "1v1");

		Assert.Single(Build([ours], [pro]));
	}

	[Fact]
	public void Leaves_out_non_shares_uncollected_rows_and_missing_values()
	{
		var uncollected = Ours(1, 30, 60);
		uncollected.Collected = false;

		Assert.Empty(Build([Ours(1, 4000, 60, PlayerMetricId.Adr)], [Pro(null, 80, PlayerMetricId.Adr)]));
		Assert.Empty(Build([Ours(1, 30, 60, PlayerMetricId.RepeatedDeathZone, "Mirage")],
			[Pro(MapName.Mirage, 0.3, PlayerMetricId.RepeatedDeathZone, "Mirage")]));
		Assert.Empty(Build([uncollected], [Pro(null, 0.6)]));
		Assert.Empty(Build([Ours(1, 30, 60)], []));
	}

	#endregion

	#region Private Methods

	private static IReadOnlyList<ProComparisonDto> Build(PlayerMatchMetric[] ours, ProBenchmark[] values) =>
		ProComparisonBuilder.Build(MapName.Mirage, ours, values);

	private static PlayerMatchMetric Ours(
		long player, int numerator, int sample, PlayerMetricId id = PlayerMetricId.Kast, string variant = "") => new()
		{
			SteamId64 = player,
			Side = MapSide.CT,
			MetricId = (int)id,
			Variant = variant,
			Numerator = numerator,
			SampleSize = sample,
			Collected = true
		};

	private static ProBenchmark Pro(
		MapName? map, double? median, PlayerMetricId id = PlayerMetricId.Kast, string variant = "", bool small = false) => new()
		{
			SmallSample = small,
			MapName = map,
			Side = MapSide.CT,
			MetricId = (int)id,
			Variant = variant,
			Median = median,
			Percentile25 = median,
			Percentile75 = median,
			Players = median is null ? 2 : 5,
			Samples = 500
		};

	#endregion
}
