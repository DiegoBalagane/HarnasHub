#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.MatchAnalysis;

#endregion

namespace HarnasHub.Tests.Application.Common.Demos;

/// <summary>The counting rules: team A (1, 2) starts on T, team B (3, 4) on CT; a round ends 85 s after freeze end.</summary>
public class DemoCombatTotalsTests
{
	#region Public Methods

	[Fact]
	public void TradedDeathCountsForKast()
	{
		var totals = Compute(Kill(3, 1, 10f), Kill(2, 3, 14f));

		Assert.Equal(1, totals[1].KastRounds);
	}

	[Fact]
	public void DeathAvengedTooLateDoesNotCountForKast()
	{
		var totals = Compute(Kill(3, 1, 10f), Kill(2, 3, 16f));

		Assert.Equal(0, totals[1].KastRounds);
	}

	[Fact]
	public void PlayerWithoutAnyEventSurvivedTheRound()
	{
		var totals = Compute(Kill(3, 1, 10f));

		Assert.Equal(1, totals[2].KastRounds);
		Assert.Equal(1, totals[4].KastRounds);
		Assert.Equal(0, totals[2].Deaths);
	}

	[Fact]
	public void WorldDeathAfterTheRoundIsNotADeath()
	{
		var totals = Compute(WorldDeath(1, 90f));

		Assert.Equal(0, totals[1].Deaths);
		Assert.Equal(1, totals[1].KastRounds);
	}

	[Fact]
	public void WorldDeathDuringTheRoundIsADeathButNotTheEntry()
	{
		var totals = Compute(WorldDeath(1, 5f), Kill(3, 2, 10f));

		Assert.Equal(1, totals[1].Deaths);
		Assert.Equal(0, totals[1].EntryDeaths);
		Assert.Equal(1, totals[2].EntryDeaths);
		Assert.Equal(1, totals.Values.Sum(p => p.EntryDeaths));
		Assert.Equal(1, totals.Values.Sum(p => p.EntryKills));
	}

	[Fact]
	public void TeamKillIsADeathButNeitherAKillNorTheEntry()
	{
		var totals = Compute(Kill(1, 2, 5f) with { IsTeamKill = true }, Kill(3, 1, 10f));

		Assert.Equal(0, totals[1].Kills);
		Assert.Equal(1, totals[2].Deaths);
		Assert.Equal(1, totals[3].EntryKills);
		Assert.Equal(0, totals[2].EntryDeaths);
	}

	[Fact]
	public void AssistOnAnOpponentsSelfKillCounts()
	{
		var selfKill = WorldDeath(1, 5f) with { Assister = new DemoKillParticipant(3, "p3", MapSide.CT, null) };

		var totals = Compute(selfKill);

		Assert.Equal(1, totals[3].Assists);
		Assert.Equal(0, totals[1].KastRounds);
	}

	[Fact]
	public void TwoKillsInARoundAreOneMultiKill()
	{
		var totals = Compute(Kill(3, 1, 10f), Kill(3, 2, 12f));

		Assert.Equal(2, totals[3].Kills);
		Assert.Equal(1, totals[3].MultiKillRounds[2]);
	}

	#endregion

	#region Private Methods

	private static IReadOnlyDictionary<long, DemoPlayerCombat> Compute(params DemoKill[] kills) =>
		DemoCombatTotals.Compute([MatchTimelineFactory.Round(1, MapSide.CT)], kills);

	private static DemoKill Kill(long killer, long victim, float seconds) => MatchTimelineFactory.Kill(1, killer, victim, seconds: seconds);

	private static DemoKill WorldDeath(long victim, float seconds) => Kill(3, victim, seconds) with { Killer = null };

	#endregion
}
