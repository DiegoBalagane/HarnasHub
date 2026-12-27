#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>Replaces every SteamID with a number from 1 and every name with "p{number}" before a training timeline is
/// stored. SteamID 0 (bots) stays 0.</summary>
public static class TimelineAnonymizer
{
	#region Public Methods

	/// <summary>A copy of <paramref name="timeline"/> without any real SteamID or name.</summary>
	public static DemoTimeline Anonymize(DemoTimeline timeline)
	{
		var numbers = new Dictionary<long, long> { [0] = 0 };

		long Id(long steamId64)
		{
			if (!numbers.TryGetValue(steamId64, out var number))
			{
				numbers[steamId64] = number = numbers.Count;
			}

			return number;
		}

		long? OptionalId(long? steamId64) => steamId64 is { } id ? Id(id) : null;
		string Name(long steamId64) => $"p{Id(steamId64)}";
		List<long> Ids(IReadOnlyList<long> ids) => ids.Select(Id).ToList();
		DemoKillParticipant Person(DemoKillParticipant p) => p with { SteamId64 = Id(p.SteamId64), Name = Name(p.SteamId64) };
		DemoBombEvent? Bomb(DemoBombEvent? bomb) => bomb is null ? null : bomb with
		{
			PlayerSteamId64 = OptionalId(bomb.PlayerSteamId64),
			PlayerName = bomb.PlayerSteamId64 is { } id ? Name(id) : null
		};

		// Rosters first, so the players get the numbers 1-10 and anyone else follows.
		var rounds = timeline.Rounds.Select(r => r with
		{
			TerroristSteamIds = Ids(r.TerroristSteamIds),
			CounterTerroristSteamIds = Ids(r.CounterTerroristSteamIds),
			BombPlant = Bomb(r.BombPlant),
			BombDefuse = Bomb(r.BombDefuse)
		}).ToList();

		return timeline with
		{
			Rounds = rounds,
			Stats = timeline.Stats is null ? null : timeline.Stats with
			{
				Players = timeline.Stats.Players
					.Select(p => p with { SteamId64 = Id(p.SteamId64), PlayerName = Name(p.SteamId64) })
					.ToList(),
				Rounds = timeline.Stats.Rounds
					.Select(r => r with { TerroristSteamIds = Ids(r.TerroristSteamIds), CounterTerroristSteamIds = Ids(r.CounterTerroristSteamIds) })
					.ToList()
			},
			Grenades = timeline.Grenades
				.Select(g => g with
				{
					ThrowerSteamId64 = OptionalId(g.ThrowerSteamId64),
					ThrowerName = g.ThrowerSteamId64 is { } id ? Name(id) : string.Empty
				})
				.ToList(),
			Kills = timeline.Kills
				.Select(k => k with
				{
					Killer = k.Killer is null ? null : Person(k.Killer),
					Victim = Person(k.Victim),
					Assister = k.Assister is null ? null : Person(k.Assister)
				})
				.ToList(),
			Economy = timeline.Economy
				.Select(e => e with { Players = e.Players.Select(p => p with { SteamId64 = Id(p.SteamId64), Name = Name(p.SteamId64) }).ToList() })
				.ToList(),
			Blinds = timeline.Blinds.Select(b => b with { Attacker = Person(b.Attacker), Victim = Person(b.Victim) }).ToList(),
			Positions = timeline.Positions.Select(t => t with { SteamId64 = Id(t.SteamId64) }).ToList(),
			Damage = timeline.Damage.Select(d => d with { SteamId64 = Id(d.SteamId64) }).ToList(),
			UtilityHits = timeline.UtilityHits?
				.Select(h => h with { ThrowerSteamId64 = Id(h.ThrowerSteamId64), VictimSteamId64 = Id(h.VictimSteamId64) })
				.ToList()
		};
	}

	#endregion
}
