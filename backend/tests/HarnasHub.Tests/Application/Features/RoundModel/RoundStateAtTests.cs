#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Application.Features.RoundModel.Shared;
using Xunit;
using static HarnasHub.Tests.Application.Features.RoundModel.RoundTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

/// <summary>The state of a round at any second, and what the utility hits of a timeline keep and lose.</summary>
public class RoundStateAtTests
{
	#region Public Methods

	[Fact]
	public void A_state_counts_deaths_and_the_plant_up_to_that_second_inclusive()
	{
		var round = Assert.Single(RoundStateExtractor.Rounds(Timeline([Round(plant: 40f)], kills: [Kill(6, 20f), Kill(1, 50f)])));

		Assert.Equal((5, 5), (round.StateAt(19.9f).TAlive, round.StateAt(19.9f).CtAlive));
		Assert.Equal((5, 4), (round.StateAt(20f).TAlive, round.StateAt(20f).CtAlive));
		Assert.False(round.StateAt(39.9f).BombPlanted);
		Assert.True(round.StateAt(40f).BombPlanted);
		Assert.Equal(4, round.StateAt(60f).TAlive);
		Assert.Equal(100f, round.Duration);
	}

	[Fact]
	public void Excluding_a_player_drops_every_hit_they_took_or_dealt()
	{
		var timeline = Timeline() with { UtilityHits = [Hit(1, 6), Hit(2, 7), Hit(6, 1)] };

		var result = RoundParticipants.Exclude(timeline, [1]);

		Assert.Equal(2, Assert.Single(result.UtilityHits!).ThrowerSteamId64);
	}

	[Fact]
	public void Anonymizing_replaces_the_steam_ids_of_hits()
	{
		const long real = 76561198000000001;
		var timeline = Timeline() with { UtilityHits = [Hit(real, real + 1)] };

		var hit = Assert.Single(TimelineAnonymizer.Anonymize(timeline).UtilityHits!);

		Assert.NotEqual(real, hit.ThrowerSteamId64);
		Assert.NotEqual(real + 1, hit.VictimSteamId64);
		Assert.NotEqual(hit.ThrowerSteamId64, hit.VictimSteamId64);
	}

	#endregion

	#region Private Methods

	private static DemoUtilityHit Hit(long thrower, long victim) =>
		new(2, 10f, thrower, victim, 30, DemoUtilityKind.HighExplosive, false);

	#endregion
}
