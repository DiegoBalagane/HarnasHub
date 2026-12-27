#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.RoundModel;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class PlayHelpersTests
{
	#region Public Methods

	[Fact]
	public void The_table_smooths_towards_the_overall_rate_and_skips_the_rated_series()
	{
		var table = new TableChance(
		[
			new TableRound("a", true, [PlayFactory.Even]),
			new TableRound("a", true, [PlayFactory.Even])
		]);

		Assert.Equal(0.5, table.Terrorist(PlayFactory.Even, "a"), 6);
		var other = table.Terrorist(PlayFactory.Even, "b");
		Assert.InRange(other, 0.99, 1d);
		Assert.Equal(0d, table.Terrorist(PlayFactory.Even with { TAlive = 0 }, "b"));
	}

	[Theory]
	[InlineData(0f, true, ThrowMovement.Standing)]
	[InlineData(100f, true, ThrowMovement.Walking)]
	[InlineData(200f, true, ThrowMovement.Running)]
	[InlineData(0f, false, ThrowMovement.Jumping)]
	public void The_lineup_names_the_movement(float speed, bool onGround, ThrowMovement expected) =>
		Assert.Equal(expected, ThrowSelection.Lineup(new DemoThrowLineup(1, 2, 3, 4, 5, speed, onGround, false))!.Movement);

	[Fact]
	public void The_median_and_the_representative_prefer_a_throw_with_a_lineup()
	{
		var lineup = new DemoThrowLineup(1, 2, 3, 4, 5, 0, true, false);

		var chosen = ThrowSelection.Representative(
			[PlayFactory.Throw(0f, id: 1), PlayFactory.Throw(50f, id: 2, lineup: lineup)]);

		Assert.Equal(2, chosen.Id);
		Assert.Equal(2.5f, ThrowSelection.Median([4f, 1f, 3f, 2f]));
		Assert.Null(ThrowSelection.Lineup(null));
	}

	[Fact]
	public void Flashes_and_damage_are_credited_to_their_grenade()
	{
		var timeline = WithGrenades(
		[
			Grenade(1, DemoGrenadeType.Flash, 10f),
			Grenade(2, DemoGrenadeType.HighExplosive, 20f),
			Grenade(3, DemoGrenadeType.Molotov, 30f, x: 0f),
			Grenade(4, DemoGrenadeType.Molotov, 31f, x: 3000f)
		]) with
		{
			Blinds = [Blind(6, 10.2f, false), Blind(2, 10.3f, true), Blind(7, 15f, false)],
			UtilityHits =
			[
				new DemoUtilityHit(2, 20.1f, 1, 6, 40, DemoUtilityKind.HighExplosive, false),
				new DemoUtilityHit(2, 20.1f, 1, 2, 30, DemoUtilityKind.HighExplosive, true),
				new DemoUtilityHit(2, 33f, 1, 6, 8, DemoUtilityKind.Fire, false)
			]
		};

		var effects = new ThrowEffects(timeline);
		var grenades = timeline.Grenades;

		Assert.Equal((1, 1), effects.Blinded(grenades[0]));
		Assert.Equal(40, effects.Damage(grenades[1]));
		// Without a victim position the newer of two burning fires is credited.
		Assert.Equal(0, effects.Damage(grenades[2]));
		Assert.Equal(8, effects.Damage(grenades[3]));
		Assert.Null(effects.Damage(grenades[0]));
	}

	[Fact]
	public void Older_timelines_without_hits_report_no_damage_rather_than_zero()
	{
		var timeline = WithGrenades([Grenade(1, DemoGrenadeType.HighExplosive, 20f)]);

		Assert.Null(new ThrowEffects(timeline).Damage(timeline.Grenades[0]));
	}

	#endregion

	#region Private Methods

	private static DemoTimeline WithGrenades(IReadOnlyList<DemoGrenade> grenades) =>
		RoundTimelineFactory.Timeline() with { Grenades = grenades };

	private static DemoGrenade Grenade(int id, DemoGrenadeType type, float detonation, float x = 0f) =>
		new(id, 2, type, 1, "p1", MapSide.T, detonation - 2f, Position(0f), Position(x)) { DetonationSecond = detonation };

	private static DemoPosition Position(float x) => new(x, 0, 0, 0.5f, 0.5f);

	private static DemoBlind Blind(long victim, float second, bool teamFlash) => new(
		2, second, new DemoKillParticipant(1, "p1", MapSide.T, null),
		new DemoKillParticipant(victim, $"p{victim}", teamFlash ? MapSide.T : MapSide.CT, null), 2f, teamFlash);

	#endregion
}
