#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Splits a round into phases from the positions, the landed grenades and the bomb.</summary>
public static class PhaseDetector
{
	#region Public Methods

	/// <summary>The phases of the round, or the reason it cannot become a tactic.</summary>
	public static PhaseResult Detect(SideRound round, MapLayout layout)
	{
		if (round.Play is not { } play)
		{
			return new PhaseResult(null, "inny rodzaj rundy albo brak początku rundy");
		}

		if (play.Plant is { Site: null })
		{
			return new PhaseResult(null, "nieznany site podłożenia");
		}

		var end = LastSecond(play);
		var beforePlant = play.Plant is { } plant ? Math.Min(end, (int)MathF.Floor(plant.Second)) : end;
		if (Target(play, layout, end) is not { } site)
		{
			return new PhaseResult(null, "nikt nie wszedł na site");
		}

		if (layout.Site(site) is null)
		{
			return new PhaseResult(null, "nieznane położenie site'u");
		}

		var reached = true;
		if (Entry(play, layout, site, beforePlant, s => layout.OnSite(s, site)) is not { } entry)
		{
			// A cheap round often dies on the way; where it was heading is still the play.
			var near = play.Kind.ByFrequency()
				? Entry(play, layout, site, beforePlant, s => Outside(layout, s, site))
					?? Furthest(play, layout, site, beforePlant)
				: null;
			if (near is null)
			{
				return new PhaseResult(null, "brak wejścia na site");
			}

			(entry, reached) = (near.Value, false);
		}

		var entryStart = play.TerroristThrows
			.Where(t => t.Second >= entry - BestPlaysRules.ExecuteLeadSeconds
				&& t.Second <= entry + BestPlaysRules.ExecuteTailSeconds
				&& (play.Plant is null || t.Second < play.Plant.Second)
				&& layout.NearSite(t.Land, site))
			.Select(t => (int?)Math.Min(entry, (int)MathF.Floor(t.Second)))
			.Min() ?? Math.Max(0, entry - (int)BestPlaysRules.ExecuteTailSeconds);

		var starts = play.Side == MapSide.T
			? Terrorist(play, layout, site, entryStart)
			: CounterTerrorist(round, play, layout, site, entryStart, beforePlant, end);
		return new PhaseResult(
			new RoundPhases(site, entryStart, entry, starts.OrderBy(s => s.Second).ThenBy(s => s.Phase).ToList()) { Reached = reached },
			null);
	}

	/// <summary>When the setup is read: early enough to show all five before the first grenade that matters (T side), the
	/// first kill and the first phase. CT grenades fly from the first seconds, before anybody has taken a position, so
	/// they do not move it.</summary>
	public static int SetupSecond(RoundPlay play, RoundPhases phases, float? firstThrow)
	{
		var second = play.Side == MapSide.T ? BestPlaysRules.TerroristSetupSecond : BestPlaysRules.CounterTerroristSetupSecond;
		if (play.Side == MapSide.T && firstThrow is { } thrown)
		{
			second = Math.Min(second, (int)MathF.Floor(thrown));
		}

		if (play.Kills.Count > 0)
		{
			second = Math.Min(second, (int)MathF.Floor(play.Kills[0].Second) - 1);
		}

		if (phases.Starts.Count > 0)
		{
			second = Math.Min(second, phases.Starts[0].Second - 1);
		}

		return Math.Max(0, second);
	}

	/// <summary>The first CT player from another part of the map who is clearly on the way to the attacked site, and
	/// when.</summary>
	public static (long PlayerId, int Second)? Rotation(
		IEnumerable<PlayerLine> players, MapLayout layout, DemoBombSite site, int entryStart, int until)
	{
		var centre = layout.Site(site)!;
		var away = players
			.Select(p => (Player: p, From: p.At(entryStart)))
			.Where(x => x.From is not null && layout.Area(x.From) is { } area && area != Area(site))
			.ToList();

		for (var second = entryStart + 1; second <= until; second++)
		{
			foreach (var (player, from) in away)
			{
				if (player.At(second) is { } now
					&& centre.DistanceTo(from!) - centre.DistanceTo(now) >= BestPlaysRules.RotationApproach)
				{
					return (player.Id, second);
				}
			}
		}

		return null;
	}

	#endregion

	#region Private Methods

	private static List<PhaseStart> Terrorist(
		RoundPlay play, MapLayout layout, DemoBombSite site, int entryStart)
	{
		var starts = new List<PhaseStart>
		{
			new(site == DemoBombSite.A ? PlayPhase.ExecuteA : PlayPhase.ExecuteB, entryStart)
		};

		if (Stays(second => Count(play.Team, second, layout.OnMid), 0, entryStart, BestPlaysRules.GroupPlayers)
			.FirstOrDefault(s => s.Length >= BestPlaysRules.ControlSeconds) is { } mid)
		{
			starts.Add(new PhaseStart(PlayPhase.MidControl, OpeningThrow(mid.From)));
		}

		if (ControlledZone(play, layout, entryStart) is { } control)
		{
			starts.Add(control);
		}

		if (TurnedAway(play, layout, site, entryStart) is { } turned)
		{
			starts.Add(new PhaseStart(PlayPhase.Rotation, turned));
		}

		if (play.Plant is { } plant)
		{
			var planted = (int)MathF.Floor(plant.Second);
			starts.Add(new PhaseStart(PlayPhase.Plant, planted));
			if (play.Duration - (planted + BestPlaysRules.PostPlantDelay) >= BestPlaysRules.PostPlantMinLeft)
			{
				starts.Add(new PhaseStart(PlayPhase.PostPlant, planted + BestPlaysRules.PostPlantDelay));
			}
		}

		return starts;

		int OpeningThrow(int arrived) => play.TerroristThrows
			.Where(t => t.Second >= arrived - BestPlaysRules.MidLeadSeconds && t.Second <= arrived && layout.OnMid(t.Land))
			.Select(t => (int?)MathF.Floor(t.Second))
			.Min() ?? arrived;
	}

	private static List<PhaseStart> CounterTerrorist(
		SideRound round, RoundPlay play, MapLayout layout, DemoBombSite site, int entryStart, int beforePlant, int end)
	{
		var starts = new List<PhaseStart> { new(PlayPhase.Hold, entryStart) };

		var midUntil = Math.Min(entryStart, BestPlaysRules.CounterTerroristMidBefore);
		// Cheap rounds take mid without grenades too.
		if ((play.Kind.ByFrequency() || round.Throws.Any(t => t.Second < midUntil && layout.OnMid(t.Land)))
			&& Stays(second => Count(play.Team, second, layout.OnMid), 0, midUntil, BestPlaysRules.GroupPlayers)
				.FirstOrDefault(s => s.Length >= BestPlaysRules.ControlSeconds) is { } mid)
		{
			starts.Add(new PhaseStart(PlayPhase.MidControl, mid.From));
		}

		if (Rotation(play.Team, layout, site, entryStart, beforePlant) is { } rotation)
		{
			starts.Add(new PhaseStart(PlayPhase.Rotation, rotation.Second));
		}

		if (play.Plant is { } plant)
		{
			var planted = (int)MathF.Floor(plant.Second);
			starts.Add(new PhaseStart(PlayPhase.Plant, planted));
			if ((plant.At ?? layout.Site(site)) is { } bomb && RetakeStart(round, play, bomb, planted, end) is { } retake)
			{
				starts.Add(new PhaseStart(PlayPhase.Retake, retake));
			}
		}

		return starts;
	}

	// The site of the plant, else the first one three living T players stood on together.
	private static DemoBombSite? Target(RoundPlay play, MapLayout layout, int end)
	{
		if (play.Plant is { } plant)
		{
			return plant.Site;
		}

		var sites = new[] { DemoBombSite.A, DemoBombSite.B };
		if (!play.Kind.ByFrequency())
		{
			return First((s, site) => layout.OnSite(s, site), BestPlaysRules.TargetPlayers);
		}

		// On the site, else right outside it, else anywhere on the way to it.
		return First((s, site) => layout.OnSite(s, site), BestPlaysRules.FrequentTargetPlayers)
			?? First((s, site) => Outside(layout, s, site), BestPlaysRules.GroupPlayers)
			?? First((s, site) => layout.Area(s) == Area(site), BestPlaysRules.GroupPlayers);

		DemoBombSite? First(Func<Spot, DemoBombSite, bool> where, int count)
		{
			for (var second = 0; second <= end; second++)
			{
				foreach (var site in sites)
				{
					if (Count(play.Terrorists, second, s => where(s, site)) >= count)
					{
						return site;
					}
				}
			}

			return null;
		}
	}

	// Right outside a site, on its side of the map.
	private static bool Outside(MapLayout layout, Spot spot, DemoBombSite site) =>
		layout.NearSite(spot, site) && layout.Area(spot) == Area(site);

	// The last stay of a group before the plant, or the first one without a plant; a lone planter counts when there was
	// no group.
	private static int? Entry(RoundPlay play, MapLayout layout, DemoBombSite site, int until, Func<Spot, bool> where)
	{
		foreach (var players in new[] { BestPlaysRules.GroupPlayers, 1 })
		{
			var stays = Stays(second => Count(play.Terrorists, second, where), 0, until + 1, players);
			if (stays.Count > 0)
			{
				return (play.Plant is null ? stays[0] : stays[^1]).From;
			}
		}

		return null;
	}

	// The second a pair on that side of the map got closest to the site. Being on a side starts just outside the spawn,
	// so the first such second would call every stopped round a rush.
	private static int? Furthest(RoundPlay play, MapLayout layout, DemoBombSite site, int until)
	{
		var centre = layout.Site(site)!;
		return Enumerable.Range(0, until + 1)
			.Select(second => (Second: second, Distances: play.Terrorists
				.Select(p => p.At(second))
				.OfType<Spot>()
				.Where(spot => layout.Area(spot) == Area(site))
				.Select(centre.DistanceTo)
				.Order()
				.ToList()))
			.Where(x => x.Distances.Count >= BestPlaysRules.GroupPlayers)
			.OrderBy(x => x.Distances[BestPlaysRules.GroupPlayers - 1])
			.ThenBy(x => x.Second)
			.Select(x => (int?)x.Second)
			.FirstOrDefault();
	}

	// The callout a group held for the longest time, long enough before the entry to be a part of the plan.
	private static PhaseStart? ControlledZone(RoundPlay play, MapLayout layout, int entryStart)
	{
		var zones = MapZones.For(layout.Map).Where(z => z.Kind == MapZoneKind.Callout && !MapLayout.IsMid(z));
		return zones
			.SelectMany(zone => Stays(
					second => Count(play.Team, second, s => layout.Zone(s) == zone), 0, entryStart, BestPlaysRules.GroupPlayers)
				.Where(s => s.Length >= BestPlaysRules.ControlSeconds && s.From <= entryStart - BestPlaysRules.MapControlLeadSeconds)
				.Select(s => (Zone: zone.Name, Stay: s)))
			.OrderByDescending(x => x.Stay.Length)
			.ThenBy(x => x.Stay.From)
			.ThenBy(x => x.Zone, StringComparer.Ordinal)
			.Select(x => new PhaseStart(PlayPhase.MapControl, x.Stay.From, x.Zone))
			.FirstOrDefault();
	}

	// The second a group that had shown up at the other site, with grenades, left it.
	private static int? TurnedAway(RoundPlay play, MapLayout layout, DemoBombSite site, int entryStart)
	{
		var other = site == DemoBombSite.A ? DemoBombSite.B : DemoBombSite.A;
		int Near(int second) => Count(play.Team, second, s => layout.NearSite(s, other) && layout.Area(s) != Area(site));

		if (Stays(Near, 0, entryStart, BestPlaysRules.FakePlayers).LastOrDefault(s => s.Length >= BestPlaysRules.FakeSeconds) is not { } stay
			|| play.TerroristThrows.Count(t => t.Second < entryStart && layout.NearSite(t.Land, other)) < BestPlaysRules.FakeThrows)
		{
			return null;
		}

		for (var second = stay.From + stay.Length; second < entryStart; second++)
		{
			if (Near(second) < BestPlaysRules.GroupPlayers)
			{
				return second;
			}
		}

		return null;
	}

	private static int? RetakeStart(SideRound round, RoundPlay play, Spot bomb, int planted, int end)
	{
		for (var second = planted + 1; second <= end; second++)
		{
			if (Count(play.Team, second, s => s.DistanceTo(bomb) <= BestPlaysRules.RetakeRadius) < BestPlaysRules.GroupPlayers)
			{
				continue;
			}

			var until = second + BestPlaysRules.RetakeActionSeconds;
			if (play.Kills.Any(k => k.Second >= second && k.Second <= until)
				|| round.Throws.Any(t => t.Second >= second && t.Second <= until
					&& t.Land.DistanceTo(bomb) <= BestPlaysRules.RetakeThrowRadius))
			{
				return second;
			}
		}

		return null;
	}

	private static MapArea Area(DemoBombSite site) => site == DemoBombSite.A ? MapArea.A : MapArea.B;

	private static int Count(IReadOnlyList<PlayerLine> players, int second, Func<Spot, bool> where) =>
		players.Count(p => p.At(second) is { } spot && where(spot));

	private static int LastSecond(RoundPlay play) => (int)MathF.Floor(play.Duration);

	// Stretches of seconds in [from, until) with enough players, short breaks bridged.
	// Shared with the site entry of the pro comparison, so "a stay" means the same thing everywhere.
	internal static List<Stay> Stays(Func<int, int> count, int from, int until, int players)
	{
		var stays = new List<Stay>();
		for (var second = from; second < until; second++)
		{
			if (count(second) < players)
			{
				continue;
			}

			if (stays.Count > 0 && second - (stays[^1].From + stays[^1].Length) < BestPlaysRules.StayGapSeconds)
			{
				stays[^1] = stays[^1] with { Length = second - stays[^1].From + 1 };
			}
			else
			{
				stays.Add(new Stay(second, 1));
			}
		}

		return stays;
	}

	#endregion

	#region Private Types

	internal sealed record Stay(int From, int Length);

	#endregion
}
