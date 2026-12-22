#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Benchmarks;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Tools.Benchmarks;

public class BenchmarkAggregatorTests
{
	#region Public Methods

	[Fact]
	public void Aggregate_TakesMedianAndQuartilesOverPlayers()
	{
		// KAST needs 100 rounds: four qualified players at 0.5, 0.6, 0.7 and 0.8.
		var match = Match(MapName.Mirage, Player(1, 50, 100), Player(2, 60, 100), Player(3, 70, 100), Player(4, 80, 100));

		var row = Assert.Single(BenchmarkAggregator.Aggregate([match], RoleMap.Empty, 4));

		Assert.Equal(BenchmarkRow.Ok, row.Status);
		Assert.Null(row.Role);
		Assert.Equal((4, 4, 400), (row.Players, row.PlayersSeen, row.Samples));
		Assert.Equal(0.65, row.Median!.Value, 10);
		Assert.Equal(0.575, row.Percentile25!.Value, 10);
		Assert.Equal(0.725, row.Percentile75!.Value, 10);
	}

	[Fact]
	public void Aggregate_AddsAPlayersDemosUpBeforeCheckingTheMinimum()
	{
		var first = Match(MapName.Mirage, Player(1, 30, 60));
		var second = Match(MapName.Mirage, Player(1, 30, 60));

		var row = Assert.Single(BenchmarkAggregator.Aggregate([first, second], RoleMap.Empty, 1));

		Assert.Equal((1, 120), (row.Players, row.Samples));
		Assert.Equal(0.5, row.Median);
	}

	[Fact]
	public void Aggregate_ReportsNoData_WhenTooFewPlayersReachTheMinimum()
	{
		var match = Match(MapName.Mirage, Player(1, 50, 100), Player(2, 60, 99));

		var row = Assert.Single(BenchmarkAggregator.Aggregate([match], RoleMap.Empty, 2));

		Assert.Equal(BenchmarkRow.NoData, row.Status);
		Assert.Null(row.Median);
		Assert.Null(row.Percentile25);
		Assert.Null(row.Percentile75);
		Assert.Equal((1, 2, 100), (row.Players, row.PlayersSeen, row.Samples));
	}

	[Fact]
	public void Aggregate_KeepsMapsAndSidesApart()
	{
		var mirage = Match(MapName.Mirage, Player(1, 50, 100), Player(2, 50, 100, MapSide.CT));
		var nuke = Match(MapName.Nuke, Player(1, 90, 100));

		var rows = BenchmarkAggregator.Aggregate([mirage, nuke], RoleMap.Empty, 1);

		Assert.Equal(
			[(MapName.Mirage, MapSide.CT), (MapName.Mirage, MapSide.T), (MapName.Nuke, MapSide.T)],
			rows.Select(r => (r.Map, r.Side)));
		Assert.All(rows, r => Assert.Equal(1, r.PlayersSeen));
	}

	[Fact]
	public void Aggregate_AddsARoleGroupOnlyForPlayersWithARole()
	{
		var match = Match(MapName.Mirage, Player(1, 80, 100), Player(2, 40, 100));
		var roles = RoleMap.Parse("""{ "1": "AWPer" }""");

		var rows = BenchmarkAggregator.Aggregate([match], roles, 1);

		Assert.Equal(2, rows.Single(r => r.Role is null).Players);
		var awp = rows.Single(r => r.Role == TeamRole.AWPer);
		Assert.Equal((1, 0.8), (awp.Players, awp.Median!.Value));
	}

	#endregion

	#region Private Methods

	private static PlayerMetrics Player(long id, int numerator, int sample, MapSide side = MapSide.T) =>
		new(id, $"p{id}", [new PlayerMetric(PlayerMetricId.Kast, side, null, numerator, sample, true)]);

	private static MatchPlayerMetrics Match(MapName map, params PlayerMetrics[] players) => new(map, players);

	#endregion
}
