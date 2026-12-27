#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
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

		var row = Assert.Single(PerMap([match], 4));

		Assert.Equal(BenchmarkRow.Ok, row.Status);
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

		var row = Assert.Single(PerMap([first, second], 1));

		Assert.Equal((1, 120), (row.Players, row.Samples));
		Assert.Equal(0.5, row.Median);
	}

	[Fact]
	public void Aggregate_ReportsNoData_WhenTooFewPlayersReachTheMinimum()
	{
		var match = Match(MapName.Mirage, Player(1, 50, 100), Player(2, 60, 99));

		// Three players are needed, and neither sample level finds them.
		var row = Assert.Single(PerMap([match], 3));

		Assert.Equal(BenchmarkRow.NoData, row.Status);
		Assert.Null(row.Median);
		Assert.Null(row.Percentile25);
		Assert.Null(row.Percentile75);
		Assert.Equal((2, 2, 199), (row.Players, row.PlayersSeen, row.Samples));
	}

	[Fact]
	public void Aggregate_KeepsMapsAndSidesApart()
	{
		var mirage = Match(MapName.Mirage, Player(1, 50, 100), Player(2, 50, 100, MapSide.CT));
		var nuke = Match(MapName.Nuke, Player(1, 90, 100));

		var rows = PerMap([mirage, nuke], 1);

		Assert.Equal(
			[(MapName.Mirage, MapSide.CT), (MapName.Mirage, MapSide.T), (MapName.Nuke, MapSide.T)],
			rows.Select(r => (r.Map!.Value, r.Side)));
		Assert.All(rows, r => Assert.Equal(1, r.PlayersSeen));
	}

	[Fact]
	public void Aggregate_AddsAllMapsGroups_SummingAPlayerOverMaps()
	{
		var mirage = Match(MapName.Mirage, Player(1, 30, 60));
		var nuke = Match(MapName.Nuke, Player(1, 40, 60));

		var rows = BenchmarkAggregator.Aggregate([mirage, nuke], 1);

		var all = Assert.Single(rows, r => r.Map is null);
		Assert.Equal((1, 1, 120), (all.Players, all.PlayersSeen, all.Samples));
		Assert.Equal(70d / 120, all.Median!.Value, 10);
	}

	[Fact]
	public void Aggregate_PrefersTheFullSample_OverPlayersWhoOnlyHaveASmallOne()
	{
		// Two players reach 100 rounds; the two with 20 rounds would pull the median down if they were counted.
		var match = Match(MapName.Mirage, Player(1, 70, 100), Player(2, 80, 100), Player(3, 2, 20), Player(4, 2, 20));

		var row = Assert.Single(PerMap([match], 2));

		Assert.False(row.SmallSample);
		Assert.Equal((2, 4, 200, 100), (row.Players, row.PlayersSeen, row.Samples, row.MinimumSample));
		Assert.Equal(0.75, row.Median!.Value, 10);
	}

	[Fact]
	public void Aggregate_FallsBackToASmallSample_FromFivePlayersWithFiveEventsEachAndFortyTogether()
	{
		var match = Match(MapName.Mirage,
			Player(1, 1, 5), Player(2, 2, 8), Player(3, 5, 10), Player(4, 6, 8), Player(5, 8, 9));

		var row = Assert.Single(PerMap([match], 5));

		Assert.Equal(BenchmarkRow.Ok, row.Status);
		Assert.True(row.SmallSample);
		Assert.Equal((5, 5, 40, 5), (row.Players, row.PlayersSeen, row.Samples, row.MinimumSample));
		Assert.Equal(0.5, row.Median!.Value, 10);
	}

	[Theory]
	[InlineData(new[] { 4, 10, 10, 10, 10 }, 4)] // one player has only four events
	[InlineData(new[] { 10, 10, 10, 10 }, 4)] // four players
	[InlineData(new[] { 7, 8, 8, 8, 8 }, 5)] // 39 events together
	public void Aggregate_HasNoValue_BelowTheSmallSample(int[] samples, int counted)
	{
		var match = Match(MapName.Mirage, samples.Select((sample, i) => Player(i + 1, 1, sample)).ToArray());

		var row = Assert.Single(PerMap([match], 5));

		Assert.Equal(BenchmarkRow.NoData, row.Status);
		Assert.Null(row.Median);
		Assert.False(row.SmallSample);
		Assert.Equal((counted, samples.Length, 5), (row.Players, row.PlayersSeen, row.MinimumSample));
	}

	[Fact]
	public void Aggregate_GivesTheRepeatedDeathZoneNoSmallSample()
	{
		var match = Match(MapName.Mirage, Enumerable.Range(1, 5).Select(id => Zone(id, 5, 10)).ToArray());

		var row = Assert.Single(PerMap([match], 5));

		Assert.Null(row.Median);
		Assert.False(row.SmallSample);
		Assert.Equal((0, 5, 0, 30), (row.Players, row.PlayersSeen, row.Samples, row.MinimumSample));
	}

	[Fact]
	public void Aggregate_GivesTheRepeatedDeathZoneAValue_FromTheFullSample()
	{
		var match = Match(MapName.Mirage, Enumerable.Range(1, 5).Select(id => Zone(id, 12, 30)).ToArray());

		var row = Assert.Single(PerMap([match], 5));

		Assert.False(row.SmallSample);
		Assert.Equal((5, 150, 30), (row.Players, row.Samples, row.MinimumSample));
		Assert.Equal(0.4, row.Median!.Value, 10);
	}

	[Fact]
	public void Aggregate_SeesNoPlayers_WhenTheMetricWasNotCollected()
	{
		var match = Match(MapName.Mirage, Enumerable.Range(1, 5)
			.Select(id => new PlayerMetrics(id, $"p{id}",
				[new PlayerMetric(PlayerMetricId.FlashToKill, MapSide.T, null, 0, 0, false)]))
			.ToArray());

		var row = Assert.Single(PerMap([match], 1));

		Assert.Equal((0, 0, 0), (row.PlayersSeen, row.Players, row.Samples));
		Assert.Null(row.Median);
	}

	[Fact]
	public void Aggregate_HasNoAllMapsGroup_ForPerMapMetrics()
	{
		var match = Match(MapName.Mirage, new PlayerMetrics(1, "p1",
			[new PlayerMetric(PlayerMetricId.RepeatedDeathZone, MapSide.T, "Mirage", 10, 40, true)]));

		Assert.All(BenchmarkAggregator.Aggregate([match], 1), r => Assert.NotNull(r.Map));
	}

	#endregion

	#region Private Methods

	private static List<BenchmarkRow> PerMap(IEnumerable<MatchPlayerMetrics> matches, int minimumPlayers) =>
		BenchmarkAggregator.Aggregate(matches, minimumPlayers).Where(r => r.Map is not null).ToList();

	private static PlayerMetrics Player(long id, int numerator, int sample, MapSide side = MapSide.T) =>
		new(id, $"p{id}", [new PlayerMetric(PlayerMetricId.Kast, side, null, numerator, sample, true)]);

	private static PlayerMetrics Zone(long id, int numerator, int sample) =>
		new(id, $"p{id}", [new PlayerMetric(PlayerMetricId.RepeatedDeathZone, MapSide.T, "Mirage", numerator, sample, true)]);

	private static MatchPlayerMetrics Match(MapName map, params PlayerMetrics[] players) => new(map, players);

	#endregion
}
