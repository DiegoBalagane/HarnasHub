#region Usings

using DemoFile;
using DemoFile.Game.Cs;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Infrastructure.Demos.Collectors;

/// <summary>Per-player totals plus the per-round winner/roster list the match score is computed from. Damage is counted
/// here as it happens; kills, deaths, entries and KAST are derived at the end by <see cref="DemoCombatTotals"/> from the
/// round and kill lists. Round lifecycle lives here; the combat handlers are in <c>StatsCollector.Combat.cs</c>.</summary>
internal sealed partial class StatsCollector(CsDemoParser demo, DemoRoundClock clock) : IDemoCollector
{
	#region Private Fields

	private readonly Dictionary<ulong, DemoPlayerAccumulator> _accumulators = [];
	private readonly List<DemoRoundResult> _rounds = [];
	private int _roundsPlayed;
	private readonly List<DemoUtilityHit> _utilityHits = [];

	// Same capped damage as DamageDealt, split by round, so the rounds always add up to the match total.
	private readonly Dictionary<(int Round, ulong SteamId), int> _roundDamage = [];

	// The raw material of DemoCombatTotals: who played each round and every death in it.
	private readonly List<DemoTimelineRound> _playedRounds = [];
	private readonly List<DemoKill> _kills = [];
	private HashSet<long>? _presentAtFreezeEnd;
	private bool _matchEnded;

	// CCSGameRules.GamePhase once the match is over — a second signal for a recording that stops before the win panel.
	private const int MatchEndedPhase = 5;

	// Every alive player's position as of the most recent entity update, so the coordinate read at player_death is at
	// most one tick old. The dying player's own pawn update for that tick already reports them as dead and is skipped,
	// which is exactly what we want: the last position at which they were still alive.
	private readonly Dictionary<ulong, (float X, float Y)> _lastKnownPosition = [];

	// Each player's health as of just before the next hit they take, so damage can be capped at what they actually
	// had left to lose (see OnPlayerHurt).
	private readonly Dictionary<ulong, int> _healthBeforeNextHit = [];

	private const int FullHealth = 100;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public void Subscribe()
	{
		demo.Source1GameEvents.RoundAnnounceMatchStart += _ => OnMatchStart();
		demo.Source1GameEvents.RoundStart += _ => OnRoundStart();
		demo.Source1GameEvents.CsWinPanelMatch += _ => _matchEnded = true;
		demo.Source1GameEvents.RoundFreezeEnd += _ => _presentAtFreezeEnd = DemoTeams.WithLivePawn(demo);
		demo.Source1GameEvents.RoundEnd += OnRoundEnd;
		demo.Source1GameEvents.PlayerDeath += OnPlayerDeath;
		demo.Source1GameEvents.PlayerHurt += OnPlayerHurt;
		demo.Source1GameEvents.PlayerSpawn += OnPlayerSpawn;
		demo.EntityEvents.CCSPlayerPawn.PostUpdate += OnPlayerPawnUpdate;
	}

	/// <inheritdoc />
	public void Contribute(DemoTimelineBuilder builder)
	{
		var totals = DemoCombatTotals.Compute(_playedRounds, _kills);
		var players = _accumulators.Values
			.Select(a => ToStats(a, totals.GetValueOrDefault((long)a.SteamId64) ?? new DemoPlayerCombat(), builder.MapName))
			.ToList();

		builder.Damage.AddRange(_roundDamage.Select(d => new DemoRoundDamage(d.Key.Round, (long)d.Key.SteamId, d.Value)));
		builder.UtilityHits = [.. _utilityHits];
		builder.Stats = new DemoParseResult(_roundsPlayed, builder.MapName, players, _rounds)
		{
			IsIncomplete = !_matchEnded && demo.GameRules?.GamePhase != MatchEndedPhase
		};
	}

	#endregion

	#region Private Methods

	private void OnMatchStart()
	{
		// The match proper begins here, so anything gathered up to now belongs to warmup, the knife round, or an
		// earlier match on the same recording, and is thrown away. (The clock latches the round in progress as official.)
		_accumulators.Clear();
		_rounds.Clear();
		_playedRounds.Clear();
		_kills.Clear();
		_matchEnded = false;
		_roundDamage.Clear();
		_utilityHits.Clear();
		_roundsPlayed = 0;
	}

	private void OnRoundStart()
	{
		_presentAtFreezeEnd = null;

		// Cleared per round so a player who somehow produces no pawn update before dying can't inherit a coordinate
		// from a previous round; health falls back to full for the same reason.
		_lastKnownPosition.Clear();
		_healthBeforeNextHit.Clear();
	}

	private void OnRoundEnd(Source1RoundEndEvent e)
	{
		if (!clock.IsOfficialMatchRound)
		{
			return;
		}

		_roundsPlayed++;
		RecordRoundWinner(e);
		RecordPlayedRound();
	}

	private void RecordRoundWinner(Source1RoundEndEvent e)
	{
		// A round the demo doesn't attribute to either side (an aborted round) still counts towards the per-player
		// bookkeeping, but can't contribute to the score.
		if (DemoTeams.WinnerSide(e.Winner) is not { } side)
		{
			return;
		}

		var terrorists = DemoTeams.Roster(demo, CSTeamNumber.Terrorist);
		var counterTerrorists = DemoTeams.Roster(demo, CSTeamNumber.CounterTerrorist);
		_rounds.Add(new DemoRoundResult(side, terrorists, counterTerrorists));
	}

	// Everyone who played the round needs a row, including a player who had no event in it (or in the whole match).
	private void RecordPlayedRound()
	{
		var terrorists = DemoTeams.FilterPlaying(DemoTeams.Roster(demo, CSTeamNumber.Terrorist), _presentAtFreezeEnd);
		var counterTerrorists = DemoTeams.FilterPlaying(DemoTeams.Roster(demo, CSTeamNumber.CounterTerrorist), _presentAtFreezeEnd);
		foreach (var player in demo.Players)
		{
			if (terrorists.Contains((long)player.SteamID) || counterTerrorists.Contains((long)player.SteamID))
			{
				GetOrAddAccumulator(player);
			}
		}

		_playedRounds.Add(new DemoTimelineRound(
			clock.CurrentRoundNumber, clock.RoundStartTime, clock.FreezeEndTime, clock.Now, null, DemoRoundEndReason.Other,
			terrorists, counterTerrorists, null, null));
	}

	private static DemoPlayerStats ToStats(DemoPlayerAccumulator accumulator, DemoPlayerCombat combat, MapName? mapName) => new(
		(long)accumulator.SteamId64,
		accumulator.PlayerName,
		combat.Kills,
		combat.Deaths,
		combat.Assists,
		combat.Headshots,
		accumulator.DamageDealt,
		combat.EntryKills,
		combat.EntryDeaths,
		combat.KastRounds,
		accumulator.UtilityDamage,
		combat.FlashAssists,
		combat.MultiKillRounds,
		ResolveDeathPositions(accumulator, mapName));

	private DemoPlayerAccumulator GetOrAddAccumulator(CCSPlayerController player)
	{
		if (!_accumulators.TryGetValue(player.SteamID, out var accumulator))
		{
			accumulator = new DemoPlayerAccumulator(player.SteamID, player.PlayerName);
			_accumulators[player.SteamID] = accumulator;
		}

		return accumulator;
	}

	private static IReadOnlyList<DemoDeathPosition> ResolveDeathPositions(DemoPlayerAccumulator accumulator, MapName? mapName)
	{
		if (mapName is null)
		{
			return [];
		}

		var resolved = new List<DemoDeathPosition>(accumulator.RawDeathPositions.Count);

		foreach (var (worldX, worldY, side) in accumulator.RawDeathPositions)
		{
			var fraction = MapCalibration.ToRadarFraction(mapName.Value, worldX, worldY);
			if (fraction is { } f)
			{
				resolved.Add(new DemoDeathPosition(f.X, f.Y, side));
			}
		}

		return resolved;
	}

	#endregion
}
