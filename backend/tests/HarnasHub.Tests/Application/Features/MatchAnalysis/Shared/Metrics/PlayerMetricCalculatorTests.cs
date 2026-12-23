#region Usings

using System.IO.Compression;
using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics.MetricTestSupport;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Cross-metric rules: missing data, minimum samples, side swaps, combining matches and old files.</summary>
public class PlayerMetricCalculatorTests
{
	#region Public Methods

	[Fact]
	public void Timeline_without_events_reports_every_metric_as_no_data()
	{
		var result = Calculate(Timeline(true, []));

		var metrics = result.Players.Single(p => p.SteamId64 == 1).Metrics;
		Assert.Equal(Enum.GetValues<PlayerMetricId>(), metrics.Select(m => m.Id).Distinct());
		Assert.All(metrics, m =>
		{
			Assert.Equal(PlayerMetricStatus.NotCollected, m.Status);
			Assert.Null(m.Value);
			Assert.Equal(0, m.SampleSize);
		});
	}

	[Fact]
	public void Unresolved_team_profiles_nobody()
	{
		var context = AnalysisContext.Create(Timeline(true, [Kill(1, 3, 10, true)]), []);

		Assert.Empty(PlayerMetricCalculator.Calculate(context, []).Players);
	}

	[Fact]
	public void Sides_are_kept_apart_across_halftime()
	{
		var timeline = DemoTimelineFactory.Timeline(
			[DemoTimelineFactory.Round(1, MapSide.T), DemoTimelineFactory.Round(2, MapSide.T, teamAOnT: false)], []) with
		{
			Kills = [Kill(1, 3, 10, true, opening: true), Kill(3, 1, 10, false, opening: true, round: 2)]
		};

		var result = Calculate(timeline);

		AssertCounts(Metric(result, 1, PlayerMetricId.OpeningSuccess, MapSide.T), 1, 1);
		AssertCounts(Metric(result, 1, PlayerMetricId.OpeningSuccess, MapSide.CT), 0, 1);
	}

	[Fact]
	public void Combined_matches_get_a_value_once_the_minimum_is_reached()
	{
		var match = Calculate(Timeline(true, [Kill(1, 3, 10, true, opening: true, at: At(0))]));

		var below = PlayerMetricCombiner.Combine(Enumerable.Repeat(match, 29));
		var enough = PlayerMetricCombiner.Combine(Enumerable.Repeat(match, 30));

		Assert.Null(Metric(new MatchPlayerMetrics(null, below), 1, PlayerMetricId.OpeningSuccess, MapSide.T).Value);
		var metric = Metric(new MatchPlayerMetrics(null, enough), 1, PlayerMetricId.OpeningSuccess, MapSide.T);
		Assert.Equal((30, 1.0), (metric.SampleSize, metric.Value));
	}

	[Fact]
	public void Combining_takes_the_top_zone_of_the_totals()
	{
		static MatchPlayerMetrics Match(int a, int b) => new(MapName.Mirage,
		[
			new PlayerMetrics(1, "p1",
			[
				new PlayerMetric(PlayerMetricId.RepeatedDeathZone, MapSide.T, "Mirage", Math.Max(a, b), a + b, true)
				{
					ZoneCounts = new Dictionary<string, int> { ["A"] = a, ["B"] = b }
				}
			])
		]);

		var metric = PlayerMetricCombiner.Combine([Match(20, 1), Match(0, 15)]).Single().Metrics.Single();

		Assert.Equal((20, 36), (metric.Numerator, metric.SampleSize));
	}

	[Fact]
	public void Excluded_players_leave_no_damage_behind()
	{
		var timeline = Timeline(true, []) with { Damage = [new DemoRoundDamage(1, 1, 50), new DemoRoundDamage(1, 2, 60)] };

		var filtered = RoundParticipants.Exclude(timeline, [1]);

		Assert.Equal(2, Assert.Single(filtered.Damage).SteamId64);
	}

	[Fact]
	public async Task Version_three_file_loads_and_reports_missing_data_instead_of_zero()
	{
		// No positions, damage, blinds, detonation times or grenades held at death: none of those keys existed yet.
		const string json = """
			{"formatVersion":1,"parserVersion":3,"createdAtUtc":"2026-01-01T00:00:00Z","timeline":{
			"rawMapName":"de_mirage","mapName":"Mirage","isRadarCalibrated":true,
			"rounds":[{"number":1,"endTime":100,"winnerSide":"T","endReason":"Elimination","terroristSteamIds":[1,2],"counterTerroristSteamIds":[3,4]}],
			"grenades":[],
			"kills":[{"roundNumber":1,"secondsIntoRound":10,"killer":{"steamId64":3,"name":"c","side":"CT"},"victim":{"steamId64":1,"name":"a","side":"T"},
			"weapon":"ak47","headshot":false,"wallbang":false,"throughSmoke":false,"noScope":false,"attackerBlind":false,"assistedFlash":false,"isOpening":true,"isTeamKill":false}]}}
			""";
		using var file = new MemoryStream();
		await using (var gzip = new GZipStream(file, CompressionMode.Compress, leaveOpen: true))
		{
			await gzip.WriteAsync(Encoding.UTF8.GetBytes(json));
		}

		file.Position = 0;
		var stored = await DemoTimelineSerializer.DeserializeAsync(file, CancellationToken.None);

		var result = Calculate(stored.Timeline);

		AssertCounts(Metric(result, 1, PlayerMetricId.OpeningSuccess, MapSide.T), 0, 1);
		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 1, PlayerMetricId.Adr, MapSide.T).Status);
		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 1, PlayerMetricId.UnusedGrenadeValue, MapSide.T).Status);
		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 1, PlayerMetricId.IsolatedDeaths, MapSide.T).Status);
		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 1, PlayerMetricId.EnemiesPerFlash, MapSide.T).Status);
	}

	#endregion
}
