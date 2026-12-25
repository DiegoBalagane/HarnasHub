#region Usings

using HarnasHub.Application.Features.MatchAnalysis.GetPlayerTrends;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.GetPlayerTrends;

public class GetPlayerTrendsHandlerTests
{
	#region Private Fields

	private const long Player = 76561190000000001;

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(PlayerMetricId.TradedDeaths, 9, 2, TrendDirection.Better)]
	[InlineData(PlayerMetricId.IsolatedDeaths, 9, 2, TrendDirection.Worse)]
	[InlineData(PlayerMetricId.TradedDeaths, 5, 4, TrendDirection.Unclear)]
	public async Task Compares_the_last_ten_matches_with_the_ten_before(
		PlayerMetricId id, int recentPerMatch, int previousPerMatch, TrendDirection expected)
	{
		var latest = await SeedAsync(id, 20, day => day > 10 ? recentPerMatch : previousPerMatch);

		var trend = Assert.Single((await HandleAsync(latest.Id)).Players);

		Assert.Equal((10, 10), (trend.RecentMatches, trend.PreviousMatches));
		var metric = Assert.Single(trend.Metrics);
		Assert.Equal($"{id}:T", metric.Id);
		Assert.Equal((recentPerMatch * 10, 100, previousPerMatch * 10), (metric.RecentNumerator, metric.RecentSample, metric.PreviousNumerator));
		Assert.Equal(expected, metric.Direction);
	}

	[Fact]
	public async Task Leaves_out_metrics_without_enough_samples_in_both_windows()
	{
		var latest = await SeedAsync(PlayerMetricId.TradedDeaths, 11, _ => 5);

		var trend = Assert.Single((await HandleAsync(latest.Id)).Players);

		Assert.Equal((10, 1), (trend.RecentMatches, trend.PreviousMatches));
		Assert.Empty(trend.Metrics);
	}

	[Fact]
	public async Task A_match_without_metrics_has_no_players() =>
		Assert.Empty((await HandleAsync(Guid.NewGuid())).Players);

	[Fact]
	public async Task Names_the_players_from_the_demo_and_orders_them_by_name()
	{
		var match = await SeedAsync(PlayerMetricId.TradedDeaths, 1, _ => 5);
		var other = Player + 1;
		var timeline = MatchTimelineFactory.Timeline([MatchTimelineFactory.Round(1, MapSide.T) with { TerroristSteamIds = [Player, other] }]) with
		{
			Kills =
			[
				new(1, 10f, new(Player, "Zed", MapSide.T, null), new(other, "Adam", MapSide.T, null), null, "ak47",
					false, false, false, false, false, false, true, false)
			]
		};
		await MatchTimelineAttacher.AttachAsync(_db, _storage, match.Id, timeline, DemoTimelineSerializer.CurrentParserVersion,
			[Player, other], CancellationToken.None);
		// Attaching recomputed the stored metrics from this timeline, so both players have rows.

		var players = (await HandleAsync(match.Id)).Players;

		Assert.Equal(["Adam", "Zed"], players.Select(p => p.PlayerName));
	}

	[Fact]
	public async Task Names_the_players_from_the_roster_when_the_timeline_cannot_be_read()
	{
		var match = await SeedAsync(PlayerMetricId.TradedDeaths, 1, _ => 5);
		_db.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "1", DisplayName = "Kowal", SteamId64 = Player.ToString() });
		await _db.SaveChangesAsync(CancellationToken.None);

		var player = Assert.Single((await HandleAsync(match.Id)).Players);

		Assert.Equal("Kowal", player.PlayerName);
	}

	#endregion

	#region Private Methods

	private void AddMetric(Guid matchResultId, long steamId64, PlayerMetricId id, int numerator) =>
		_db.PlayerMatchMetrics.Add(new PlayerMatchMetric
		{
			Id = Guid.NewGuid(),
			MatchResultId = matchResultId,
			SteamId64 = steamId64,
			Side = MapSide.T,
			MetricId = (int)id,
			Numerator = numerator,
			SampleSize = 10,
			Collected = true
		});

	// One match per day, each with ten samples of the metric; returns the newest.
	private async Task<MatchResult> SeedAsync(PlayerMetricId id, int count, Func<int, int> numerator)
	{
		MatchResult latest = null!;
		for (var day = 1; day <= count; day++)
		{
			latest = MatchTimelineFactory.Result();
			latest.PlayedAtUtc = new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc);
			_db.MatchResults.Add(latest);
			AddMetric(latest.Id, Player, id, numerator(day));
		}

		await _db.SaveChangesAsync(CancellationToken.None);
		return latest;
	}

	private async Task<PlayerTrendsDto> HandleAsync(Guid matchResultId) =>
		(await new GetPlayerTrendsHandler(_db, _storage, NullLogger<GetPlayerTrendsHandler>.Instance).Handle(new GetPlayerTrendsQuery(matchResultId), default)).Value;

	#endregion
}
