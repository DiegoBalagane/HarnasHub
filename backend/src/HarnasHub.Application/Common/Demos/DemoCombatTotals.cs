#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Common.Demos;

/// <summary>One player's totals that follow from the round list and the kill list alone.</summary>
public sealed class DemoPlayerCombat
{
	#region Public Properties

	/// <summary>Kills of enemies; team kills never count.</summary>
	public int Kills { get; set; }

	/// <summary>Deaths, without world or self deaths after the round was already over.</summary>
	public int Deaths { get; set; }

	/// <summary>Assists on enemy kills.</summary>
	public int Assists { get; set; }

	/// <summary>Headshot kills of enemies.</summary>
	public int Headshots { get; set; }

	/// <summary>Assists that came from a flash.</summary>
	public int FlashAssists { get; set; }

	/// <summary>Rounds in which this player got the first enemy kill.</summary>
	public int EntryKills { get; set; }

	/// <summary>Rounds in which this player was the victim of the first enemy kill.</summary>
	public int EntryDeaths { get; set; }

	/// <summary>Rounds with a kill or an assist, or survived, or the death was traded.</summary>
	public int KastRounds { get; set; }

	/// <summary>Rounds with 2, 3, 4 and 5 (or more) kills.</summary>
	public Dictionary<int, int> MultiKillRounds { get; } = new() { [2] = 0, [3] = 0, [4] = 0, [5] = 0 };

	#endregion
}

/// <summary>The single definition of kills, deaths, entries and KAST, shared by the demo parser and by the
/// recalculation of stored statistics, so the two can never disagree.</summary>
public static class DemoCombatTotals
{
	#region Public Methods

	/// <summary>Whether a death is left out of the statistics: nobody killed the player and the round was already over.</summary>
	public static bool IsIgnoredDeath(DemoKill kill, DemoTimelineRound round) =>
		kill.Killer is null
		&& (round.FreezeEndTime ?? round.StartTime) is { } origin
		&& kill.SecondsIntoRound > round.EndTime - origin;

	/// <summary>Whether the assist counts: an opponent of the victim on anything but a team kill. The game also credits it
	/// when the victim died to their own grenade.</summary>
	public static bool CountsAsAssist(DemoKill kill) =>
		kill.Assister is { } assist && !kill.IsTeamKill && assist.SteamId64 != kill.Victim.SteamId64
		&& (assist.Side is null || assist.Side != kill.Victim.Side);

	/// <summary>Totals per SteamID64 for everyone who played a round or appears in a kill.</summary>
	public static IReadOnlyDictionary<long, DemoPlayerCombat> Compute(
		IReadOnlyList<DemoTimelineRound> rounds, IReadOnlyList<DemoKill> kills)
	{
		var totals = new Dictionary<long, DemoPlayerCombat>();
		var roundByNumber = new Dictionary<int, DemoTimelineRound>();
		foreach (var round in rounds)
		{
			roundByNumber[round.Number] = round;
		}

		var killsByRound = kills.ToLookup(k => k.RoundNumber);

		// A round that never ended (truncated recording) has kills but no record; they count, KAST doesn't.
		foreach (var number in roundByNumber.Keys.Union(killsByRound.Select(g => g.Key)).Order())
		{
			var round = roundByNumber.GetValueOrDefault(number);
			var counted = killsByRound[number]
				.Where(k => round is null || !IsIgnoredDeath(k, round))
				.OrderBy(k => k.SecondsIntoRound)
				.ToList();

			AddRound(totals, round, counted);
		}

		return totals;
	}

	#endregion

	#region Private Methods

	private static void AddRound(Dictionary<long, DemoPlayerCombat> totals, DemoTimelineRound? round, List<DemoKill> kills)
	{
		var enemyKills = kills.Where(k => k.Killer is not null && !k.IsTeamKill).ToList();
		var roundKills = new Dictionary<long, int>();
		var contributed = new HashSet<long>();
		var untradedDeaths = new HashSet<long>();

		foreach (var kill in kills)
		{
			Of(totals, kill.Victim.SteamId64).Deaths++;

			if (CountsAsAssist(kill))
			{
				var assister = Of(totals, kill.Assister!.SteamId64);
				assister.Assists++;
				assister.FlashAssists += kill.AssistedFlash ? 1 : 0;
				contributed.Add(kill.Assister.SteamId64);
			}

			var isEnemyKill = kill.Killer is not null && !kill.IsTeamKill;
			if (!isEnemyKill || TradeAnalyzer.FindAvenger(enemyKills, kill) is null)
			{
				untradedDeaths.Add(kill.Victim.SteamId64);
			}

			if (!isEnemyKill)
			{
				continue;
			}

			var killerId = kill.Killer!.SteamId64;
			var killer = Of(totals, killerId);
			killer.Kills++;
			killer.Headshots += kill.Headshot ? 1 : 0;
			roundKills[killerId] = roundKills.GetValueOrDefault(killerId) + 1;
			contributed.Add(killerId);
		}

		if (enemyKills.Count > 0)
		{
			Of(totals, enemyKills[0].Killer!.SteamId64).EntryKills++;
			Of(totals, enemyKills[0].Victim.SteamId64).EntryDeaths++;
		}

		foreach (var (playerId, count) in roundKills.Where(p => p.Value >= 2))
		{
			Of(totals, playerId).MultiKillRounds[Math.Min(count, 5)]++;
		}

		if (round is null)
		{
			return;
		}

		var participants = round.TerroristSteamIds.Concat(round.CounterTerroristSteamIds).Concat(contributed).Distinct();
		foreach (var playerId in participants)
		{
			var player = Of(totals, playerId);
			if (contributed.Contains(playerId) || !untradedDeaths.Contains(playerId))
			{
				player.KastRounds++;
			}
		}
	}

	private static DemoPlayerCombat Of(Dictionary<long, DemoPlayerCombat> totals, long steamId)
	{
		if (!totals.TryGetValue(steamId, out var player))
		{
			totals[steamId] = player = new DemoPlayerCombat();
		}

		return player;
	}

	#endregion
}
