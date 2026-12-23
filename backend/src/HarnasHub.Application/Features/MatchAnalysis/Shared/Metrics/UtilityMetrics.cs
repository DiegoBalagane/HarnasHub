#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// Metrics 13 to 16 and 20: flashes, library grenades and grenades left unused.
internal static class UtilityMetrics
{
	#region Public Methods

	public static void Apply(MetricTally tally, DemoTimeline timeline, IReadOnlyList<LibraryNade> library, IReadOnlyList<RoundFacts> rounds)
	{
		var grenades = timeline.Grenades.ToLookup(g => g.RoundNumber);
		var blinds = timeline.Blinds.ToLookup(b => b.RoundNumber);

		foreach (var round in rounds)
		{
			foreach (var player in round.Ours)
			{
				var thrown = grenades[round.Round.Number].Where(g => g.ThrowerSteamId64 == player).ToList();
				var caused = blinds[round.Round.Number]
					.Where(b => b.Attacker.SteamId64 == player && b.Victim.SteamId64 != player && b.DurationSeconds >= FlashAnalyzer.MinCountedSeconds)
					.ToList();

				Flashes(tally, round, player, thrown.Where(g => g.Type == DemoGrenadeType.Flash).ToList(), caused);
				Library(tally, round, player, thrown, library, timeline.MapName?.ToString());
				Unused(tally, round, player);
			}
		}
	}

	#endregion

	#region Private Methods

	private static void Flashes(MetricTally tally, RoundFacts round, long player, List<DemoGrenade> flashes, List<DemoBlind> caused)
	{
		var side = round.Side(player);
		var enemies = caused.Where(b => !b.IsTeamFlash).ToList();
		tally.Add(player, side, PlayerMetricId.EnemiesPerFlash, enemies.Count, flashes.Count);
		tally.Add(player, side, PlayerMetricId.TeamBlindsPerFlash, caused.Count - enemies.Count, flashes.Count);

		// Blind events carry no grenade id, so each one goes to the thrower's flash that detonated closest to it.
		var detonated = flashes.Where(f => f.DetonationSecond is not null).ToList();
		var linked = enemies.ToLookup(b => detonated
			.Where(f => Math.Abs(b.SecondsIntoRound - f.DetonationSecond!.Value) <= PlayerMetricRules.FlashLinkSeconds)
			.OrderBy(f => Math.Abs(b.SecondsIntoRound - f.DetonationSecond!.Value))
			.Select(f => (int?)f.Id)
			.FirstOrDefault());

		foreach (var flash in detonated)
		{
			var converted = linked[flash.Id].Any(blind => round.EnemyKills.Any(k =>
				k.Victim.SteamId64 == blind.Victim.SteamId64
				&& round.Played(k.Killer!.SteamId64)
				&& round.Side(k.Killer.SteamId64) == side
				&& k.SecondsIntoRound >= blind.SecondsIntoRound
				&& k.SecondsIntoRound - blind.SecondsIntoRound <= PlayerMetricRules.FlashKillSeconds));
			tally.Add(player, side, PlayerMetricId.FlashToKill, converted ? 1 : 0);
		}
	}

	private static void Library(
		MetricTally tally, RoundFacts round, long player, List<DemoGrenade> thrown, IReadOnlyList<LibraryNade> library, string? map)
	{
		foreach (var grenade in thrown)
		{
			if (GrenadeLibraryComparer.ToLibraryType(grenade.Type) is not { } type
				|| grenade.Landing is not { RadarX: { } x, RadarY: { } y })
			{
				continue;
			}

			var known = library.Any(n => n.Type == type
				&& Math.Sqrt(Math.Pow(n.X - x, 2) + Math.Pow(n.Y - y, 2)) <= GrenadeLibraryComparer.MatchRadius);
			tally.Add(player, round.Side(player), PlayerMetricId.LibraryGrenades, known ? 1 : 0, variant: map);
		}
	}

	private static void Unused(MetricTally tally, RoundFacts round, long player)
	{
		if (round.DeathOf(player)?.VictimGrenades is { } held)
		{
			tally.Add(player, round.Side(player), PlayerMetricId.UnusedGrenadeValue, held.Sum(PlayerMetricRules.GrenadePrice));
		}
	}

	#endregion
}
