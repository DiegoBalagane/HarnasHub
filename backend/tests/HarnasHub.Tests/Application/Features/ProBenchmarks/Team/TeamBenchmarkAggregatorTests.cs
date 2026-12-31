#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks.Team;

/// <summary>Which pro demos give a value, and which of the values a map is compared with.</summary>
public class TeamBenchmarkAggregatorTests
{
	#region Public Methods

	[Theory]
	[InlineData(4, 0)]
	[InlineData(5, 2)]
	[InlineData(10, 2)]
	public void Should_need_five_demos_and_call_fewer_than_ten_a_small_sample(int demos, int rows)
	{
		var result = TeamBenchmarkAggregator.Aggregate(Demos(demos, series: 3));

		// One row for the map and one for all maps.
		Assert.Equal(rows, result.Count);
		Assert.All(result, r => Assert.Equal(demos < TeamBenchmarkAggregator.FullDemos, r.SmallSample));
	}

	[Theory]
	[InlineData(2, false)]
	[InlineData(3, true)]
	public void Should_need_three_series(int series, bool given)
	{
		Assert.Equal(given, TeamBenchmarkAggregator.Aggregate(Demos(10, series)).Count > 0);
	}

	[Fact]
	public void Should_add_up_the_cases_and_give_the_usual_range()
	{
		var row = TeamBenchmarkAggregator.Aggregate(Demos(5, series: 3)).First(r => r.MapName == MapName.Mirage);

		Assert.Equal((5, 3, 10, 50, 100), (row.Demos, row.Series, row.Observations, row.Numerator, row.Samples));
		Assert.Equal(0.5, row.Value);
		Assert.Equal((0.4, 0.6), (row.Low!.Value, row.High!.Value));
	}

	[Fact]
	public void Should_keep_a_setup_to_its_map_with_one_row_per_setup()
	{
		var demos = Enumerable.Range(0, 5)
			.Select(i => new DemoTeamStats(MapName.Mirage, Guid.NewGuid(), $"series-{i}",
				[
					new TeamStat(1, MapSide.CT, TeamMeasures.CtSetup, "2-1-2", 8, 8),
					new TeamStat(1, MapSide.CT, TeamMeasures.CtSetup, "3-0-2", 2, 2)
				]))
			.ToList();

		var rows = TeamBenchmarkAggregator.Aggregate(demos);

		Assert.All(rows, r => Assert.Equal(MapName.Mirage, r.MapName));
		Assert.Equal([("2-1-2", 0.8), ("3-0-2", 0.2)], rows.Select(r => (r.Variant, r.Value)));
	}

	[Theory]
	[InlineData(false, false, 0.1)]
	[InlineData(true, false, 0.2)]
	[InlineData(true, true, 0.3)]
	public void Should_prefer_a_full_sample_and_then_all_maps(bool mapIsSmall, bool allIsSmall, double expected)
	{
		var rows = new[]
		{
			ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, mapIsSmall ? 0.4 : 0.1, smallSample: mapIsSmall),
			ProReferences.Row(TeamMeasures.FullBuy, MapSide.T, allIsSmall ? 0.3 : 0.2, map: null, smallSample: allIsSmall)
		};

		var found = Assert.Single(ProReferences.Of(rows).Find(TeamMeasures.FullBuy, MapSide.T));

		Assert.Equal(expected, found.Value);
	}

	[Theory]
	[InlineData(4, ProCoverageStatus.None)]
	[InlineData(5, ProCoverageStatus.Few)]
	[InlineData(10, ProCoverageStatus.Enough)]
	[InlineData(15, ProCoverageStatus.Good)]
	public void Should_name_the_coverage_of_a_map(int demos, ProCoverageStatus expected)
	{
		Assert.Equal(expected, ProCoverage.Status(demos, 15));
	}

	#endregion

	#region Private Methods

	// Each demo holds two teams; one wins 4 of 10 full buys, the other 6.
	private static List<DemoTeamStats> Demos(int count, int series) => Enumerable.Range(0, count)
		.Select(i => new DemoTeamStats(MapName.Mirage, Guid.NewGuid(), $"series-{i % series}",
			[
				new TeamStat(1, MapSide.T, TeamMeasures.FullBuy, "", 4, 10),
				new TeamStat(2, MapSide.T, TeamMeasures.FullBuy, "", 6, 10)
			]))
		.ToList();

	#endregion
}
