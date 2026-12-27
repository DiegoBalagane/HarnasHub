#region Usings

using DemoFile.Game.Cs;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Infrastructure.Demos.Collectors;

/// <summary>Combat handlers of <see cref="StatsCollector"/>: positions, deaths, spawns and damage.</summary>
internal sealed partial class StatsCollector
{
	#region Private Methods

	private void OnPlayerPawnUpdate(CCSPlayerPawn pawn)
	{
		if (pawn is { IsAlive: true, Health: > 0, OriginalController: { } controller })
		{
			_lastKnownPosition[controller.SteamID] = (pawn.Origin.X, pawn.Origin.Y);
		}
	}

	private void OnPlayerDeath(Source1PlayerDeathEvent e)
	{
		if (!clock.IsOfficialMatchRound)
		{
			return;
		}

		if (e.Player is not { } victim)
		{
			return;
		}

		var attacker = e.Attacker is { } a && !ReferenceEquals(a, victim) ? a : null;
		var victimAccumulator = GetOrAddAccumulator(victim);
		if (attacker is not null)
		{
			GetOrAddAccumulator(attacker);
		}

		if (e.Assister is { } assist)
		{
			GetOrAddAccumulator(assist);
		}

		var kill = new DemoKill(
			clock.CurrentRoundNumber,
			clock.SecondsIntoRound(),
			attacker is null ? null : Participant(attacker),
			Participant(victim),
			e.Assister is { } assister ? Participant(assister) : null,
			e.Weapon ?? string.Empty,
			e.Headshot,
			false,
			false,
			false,
			false,
			e.Assistedflash,
			false,
			attacker is not null && attacker.CSTeamNum == victim.CSTeamNum);
		_kills.Add(kill);

		// A death left out of the totals stays off the death map too.
		var ended = _playedRounds.Count > 0 && _playedRounds[^1].Number == kill.RoundNumber ? _playedRounds[^1] : null;
		if (ended is not null && DemoCombatTotals.IsIgnoredDeath(kill, ended))
		{
			return;
		}

		var side = victim.CSTeamNum == CSTeamNumber.Terrorist ? MapSide.T : MapSide.CT;
		if (_lastKnownPosition.TryGetValue(victim.SteamID, out var position))
		{
			victimAccumulator.RawDeathPositions.Add((position.X, position.Y, side));
		}
	}

	private static DemoKillParticipant Participant(CCSPlayerController player) =>
		new((long)player.SteamID, player.PlayerName, DemoTeams.Side(player.CSTeamNum), null);

	private void OnPlayerSpawn(Source1PlayerSpawnEvent e)
	{
		if (e.Player is { } player)
		{
			_healthBeforeNextHit[player.SteamID] = FullHealth;
		}
	}

	private void OnPlayerHurt(Source1PlayerHurtEvent e)
	{
		if (e.Player is not { } victim)
		{
			return;
		}

		// player_hurt reports the weapon's *raw* damage, not the health the victim actually lost: an AWP chest shot
		// on a full-health player reports 115 and a Deagle headshot well over 200. Tracking what the victim had left
		// (this event's own Health field is their health after the hit, so it seeds the next one) and capping against
		// it is what keeps ADR comparable to HLTV's — uncapped it ran roughly 20% high on real demos. Tracked for
		// every hit, including world/fall damage that credits nobody, or the running total would drift.
		var healthBefore = _healthBeforeNextHit.TryGetValue(victim.SteamID, out var tracked) ? tracked : FullHealth;
		_healthBeforeNextHit[victim.SteamID] = e.Health;

		if (!clock.IsOfficialMatchRound || e.Attacker is not { } attacker || ReferenceEquals(attacker, victim))
		{
			return;
		}

		var damage = Math.Clamp(e.DmgHealth, 0, healthBefore);
		var isTeamHit = attacker.CSTeamNum == victim.CSTeamNum;
		RecordUtilityHit(e.Weapon, attacker, victim, damage, isTeamHit);

		// Friendly fire isn't a contribution to the round, so it stays out of ADR the same way HLTV keeps it out.
		if (isTeamHit)
		{
			return;
		}

		var accumulator = GetOrAddAccumulator(attacker);
		accumulator.DamageDealt += damage;

		var key = (clock.CurrentRoundNumber, attacker.SteamID);
		_roundDamage[key] = _roundDamage.GetValueOrDefault(key) + damage;

		if (UtilityKind(e.Weapon) is not null)
		{
			accumulator.UtilityDamage += damage;
		}
	}

	private static DemoUtilityKind? UtilityKind(string? weapon) => weapon switch
	{
		"hegrenade" => DemoUtilityKind.HighExplosive,
		"inferno" or "molotov" => DemoUtilityKind.Fire,
		_ => null
	};

	private void RecordUtilityHit(string? weapon, CCSPlayerController attacker, CCSPlayerController victim, int damage, bool isTeamHit)
	{
		// A bot has SteamID 0 and cannot be told apart from another one.
		if (damage == 0 || attacker.SteamID == 0 || victim.SteamID == 0 || UtilityKind(weapon) is not { } kind)
		{
			return;
		}

		_utilityHits.Add(new DemoUtilityHit(
			clock.CurrentRoundNumber, clock.SecondsIntoRound(), (long)attacker.SteamID, (long)victim.SteamID, damage, kind, isTeamHit));
	}

	#endregion
}
