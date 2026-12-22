#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics.MetricTestSupport;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Metrics 13 to 16 and 20.</summary>
public class UtilityMetricsTests
{
	#region Public Methods

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Flashes_count_enemies_teammates_and_conversions(bool onT)
	{
		var timeline = Timeline(onT, [Kill(2, 3, 12, onT)], [Flash(1, 10), Flash(2, 40)]) with
		{
			Blinds =
			[
				Blind(1, 3, 10), Blind(1, 4, 10, duration: 0.2f), Blind(1, 2, 10, teamFlash: true),
				Blind(1, 1, 10, teamFlash: true), Blind(1, 4, 40)
			]
		};

		var result = Calculate(timeline);

		AssertCounts(Metric(result, 1, PlayerMetricId.EnemiesPerFlash, Ours(onT)), 2, 2);
		AssertCounts(Metric(result, 1, PlayerMetricId.TeamBlindsPerFlash, Ours(onT)), 1, 2);
		AssertCounts(Metric(result, 1, PlayerMetricId.FlashToKill, Ours(onT)), 1, 2);
	}

	[Fact]
	public void Late_kill_does_not_convert_the_flash()
	{
		var timeline = Timeline(true, [Kill(2, 3, 14, true)], [Flash(1, 10)]) with { Blinds = [Blind(1, 3, 10)] };

		AssertCounts(Metric(Calculate(timeline), 1, PlayerMetricId.FlashToKill, MapSide.T), 0, 1);
	}

	[Fact]
	public void Flashes_without_detonation_times_cannot_be_linked_to_kills()
	{
		var timeline = Timeline(true, [Kill(2, 3, 12, true)], [Flash(1, 10) with { DetonationSecond = null }]) with { Blinds = [Blind(1, 3, 10)] };

		var result = Calculate(timeline);

		Assert.Equal(PlayerMetricStatus.NotCollected, Metric(result, 1, PlayerMetricId.FlashToKill, MapSide.T).Status);
		AssertCounts(Metric(result, 1, PlayerMetricId.EnemiesPerFlash, MapSide.T), 1, 1);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Throws_are_compared_with_the_library(bool onT)
	{
		var known = DemoTimelineFactory.Grenade(1, 1) with { ThrowerSteamId64 = 1 };
		var unknown = known with { Id = 2, Landing = At(0, radarX: 0.9f, radarY: 0.9f) };
		var library = new[] { new LibraryNade(Guid.NewGuid(), GrenadeType.Smoke, "CT", 0.5f, 0.6f) };

		var result = Calculate(Timeline(onT, [Kill(3, 2, 10, onT)], [known, unknown]), library);

		AssertCounts(Metric(result, 1, PlayerMetricId.LibraryGrenades, Ours(onT), "Mirage"), 1, 2);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Grenades_held_at_death_are_valued(bool onT)
	{
		var death = Kill(3, 1, 10, onT) with { VictimGrenades = ["flashbang", "flashbang", "smokegrenade"] };

		var result = Calculate(Timeline(onT, [death]));

		AssertCounts(Metric(result, 1, PlayerMetricId.UnusedGrenadeValue, Ours(onT)), 700, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.UnusedGrenadeValue, Ours(onT)), 0, 0);
	}

	#endregion
}
