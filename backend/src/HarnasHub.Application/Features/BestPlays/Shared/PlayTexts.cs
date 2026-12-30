#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Polish texts of the results. They describe what happened in rounds and never claim a cause.</summary>
public static class PlayTexts
{
	#region Names

	/// <summary>Grenade type as the interface calls it.</summary>
	public static string Label(GrenadeType type) => type switch
	{
		GrenadeType.Smoke => "Dymna",
		GrenadeType.Flash => "Flasha",
		GrenadeType.Molotov => "Molotov",
		_ => "HE"
	};

	/// <summary>The same inside a sentence.</summary>
	public static string LabelInText(GrenadeType type) => type == GrenadeType.Frag ? "HE" : Label(type).ToLowerInvariant();

	/// <summary>Seconds of the round as "0:48".</summary>
	public static string Time(float second) => DemoNadeFormatter.FormatTime(second);

	/// <summary>A place inside a sentence: "site A", "mid", "Palace" or "rejon B" outside the named zones.</summary>
	public static string Place(MapLayout layout, Spot spot) => layout.Zone(spot) switch
	{
		{ Kind: MapZoneKind.BombsiteA } => "site A",
		{ Kind: MapZoneKind.BombsiteB } => "site B",
		{ Kind: MapZoneKind.Mid } => "mid",
		{ } zone => zone.Name,
		null => Region(layout.Area(spot))
	};

	/// <summary>"Dymna: T Spawn → Mid".</summary>
	public static string NadeTitle(GrenadeType type, MapLayout layout, Spot from, Spot to) =>
		$"{Label(type)}: {layout.Zone(from)?.Name ?? Region(layout.Area(from))} → {layout.Zone(to)?.Name ?? Region(layout.Area(to))}";

	/// <summary>Name of a tactic from the moments it shows: "Zajęcie mida → wbicie na A", "Odbicie B".</summary>
	public static string TacticName(MapSide side, RoundPhases phases, IReadOnlyList<PhaseStart> steps)
	{
		bool Shows(PlayPhase phase) => steps.Any(s => s.Phase == phase);
		var site = phases.Site;

		if (side == MapSide.CT)
		{
			var defence = Shows(PlayPhase.Retake) ? $"Odbicie {site}"
				: Shows(PlayPhase.Rotation) ? $"Obrona {site} z rotacją"
				: $"Obrona {site}";
			return Shows(PlayPhase.MidControl) ? $"Zajęcie mida → {Lower(defence)}" : defence;
		}

		if (Shows(PlayPhase.Rotation))
		{
			return $"Zmyłka na {Other(site)} → wbicie na {site}";
		}

		if (Shows(PlayPhase.MidControl))
		{
			return $"Zajęcie mida → wbicie na {site}";
		}

		if (steps.FirstOrDefault(s => s is { Phase: PlayPhase.MapControl, Place: not null })?.Place is { } zone)
		{
			return $"Kontrola: {zone} → wbicie na {site}";
		}

		return phases.EntryStart <= BestPlaysRules.FastBefore ? $"Szybkie wbicie na {site}"
			: phases.EntryStart > BestPlaysRules.LateAfter ? $"Późne wbicie na {site}"
			: $"Wbicie na {site}";
	}

	/// <summary>Makes equal names differ: by the zone the entry came from, then by a number.</summary>
	public static List<string> Distinct(IReadOnlyList<(string Name, string? EntryZone)> names)
	{
		var repeated = names.GroupBy(n => n.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
		var used = new Dictionary<string, int>();
		return names
			.Select(n =>
			{
				var name = repeated.Contains(n.Name) && n.EntryZone is not null ? $"{n.Name} przez {n.EntryZone}" : n.Name;
				used[name] = used.GetValueOrDefault(name) + 1;
				return used[name] == 1 ? name : $"{name} (wersja {used[name]})";
			})
			.ToList();
	}

	/// <summary>Title of a moment.</summary>
	public static string StepTitle(PhaseStart step, MapSide side, DemoBombSite site) => step.Phase switch
	{
		PlayPhase.Setup => "Ustawienie",
		PlayPhase.MidControl => "Zajęcie mida",
		PlayPhase.MapControl => step.Place is { } zone ? $"Kontrola: {zone}" : "Utrzymanie pozycji",
		PlayPhase.ExecuteA or PlayPhase.ExecuteB => $"Wejście na {site}",
		PlayPhase.Plant => side == MapSide.T ? $"Podłożenie na {site}" : $"Bomba na {site}",
		PlayPhase.PostPlant => "Po podłożeniu",
		PlayPhase.Rotation => $"Rotacja na {site}",
		PlayPhase.Hold => $"Obrona {site}",
		PlayPhase.Retake => $"Odbijanie {site}",
		_ => "Końcówka"
	};

	#endregion

	#region Results

	/// <summary>What a grenade measurably did: "2 oślepionych rywali", "34 obrażenia"; null when nothing.</summary>
	public static string? Effect(PlayThrow thrown) => thrown switch
	{
		{ EnemiesBlinded: { } blinded and > 0 } =>
			$"{blinded} {(blinded == 1 ? "oślepiony rywal" : "oślepionych rywali")}",
		{ Damage: { } damage and > 0 } => $"{damage} {Plural(damage, "obrażenie", "obrażenia", "obrażeń")}",
		_ => null
	};

	/// <summary>How a won round ended.</summary>
	public static string Ending(DemoRoundEndReason reason) => reason switch
	{
		DemoRoundEndReason.BombExploded => "Bomba wybucha i runda jest wygrana.",
		DemoRoundEndReason.BombDefused => "Bomba rozbrojona, runda wygrana.",
		DemoRoundEndReason.TimeExpired => "Kończy się czas i runda jest wygrana.",
		_ => "Rywale wyeliminowani, runda wygrana."
	};

	/// <summary>Why there are fewer grenades than asked for.</summary>
	public static string NadesShortage(int matches, int found, int wanted) => matches == 0
		? NoDemos
		: $"Znaleziono {found} z {wanted}. Granat musi powtórzyć się tak samo w co najmniej {BestPlaysRules.ProNadeRounds} "
			+ $"rundach z {BestPlaysRules.ProSeries} spotkań i dawać efekt.";

	/// <summary>Why there are fewer tactics than asked for.</summary>
	public static string TacticsShortage(int matches, int found, int wanted) => matches == 0
		? NoDemos
		: $"Znaleziono {found} z {wanted}. Za mało podobnych rund w demkach pro na tej mapie; więcej demek da więcej taktyk.";

	#endregion

	#region Private Methods

	private const string NoDemos = "Brak demek pro na tej mapie. Dodaje je manager.";

	/// <summary>"1 runda", "2 rundy", "5 rund".</summary>
	private static string Plural(int count, string one, string few, string many) =>
		count == 1 ? one
		: count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? few
		: many;

	private static string Region(MapArea? area) => area switch
	{
		MapArea.A => "rejon A",
		MapArea.B => "rejon B",
		MapArea.Mid => "rejon mida",
		_ => "poza site'ami"
	};

	private static DemoBombSite Other(DemoBombSite site) => site == DemoBombSite.A ? DemoBombSite.B : DemoBombSite.A;

	private static string Lower(string text) => char.ToLowerInvariant(text[0]) + text[1..];

	#endregion
}
