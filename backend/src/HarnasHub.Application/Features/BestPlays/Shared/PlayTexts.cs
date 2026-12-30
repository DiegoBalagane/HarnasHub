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

		var attack = phases.Reached ? "wbicie" : "atak";
		if (Shows(PlayPhase.Rotation))
		{
			return $"Zmyłka na {Other(site)} → {attack} na {site}";
		}

		if (Shows(PlayPhase.MidControl))
		{
			return $"Zajęcie mida → {attack} na {site}";
		}

		if (steps.FirstOrDefault(s => s is { Phase: PlayPhase.MapControl, Place: not null })?.Place is { } zone)
		{
			return $"Kontrola: {zone} → {attack} na {site}";
		}

		var (fast, late) = phases.Reached ? ("Szybkie", "Późne") : ("Szybki", "Późny");
		return phases.EntryStart <= BestPlaysRules.FastBefore ? $"{fast} {attack} na {site}"
			: phases.EntryStart > BestPlaysRules.LateAfter ? $"{late} {attack} na {site}"
			: $"{char.ToUpperInvariant(attack[0])}{attack[1..]} na {site}";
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
	public static string StepTitle(PhaseStart step, MapSide side, DemoBombSite site, bool reached = true) => step.Phase switch
	{
		PlayPhase.Setup => "Ustawienie",
		PlayPhase.MidControl => "Zajęcie mida",
		PlayPhase.MapControl => step.Place is { } zone ? $"Kontrola: {zone}" : "Utrzymanie pozycji",
		PlayPhase.ExecuteA or PlayPhase.ExecuteB => reached ? $"Wejście na {site}" : $"Atak na {site}",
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

	/// <summary>How the shown round ended.</summary>
	public static string Ending(DemoRoundEndReason reason, bool won = true)
	{
		var result = won ? "wygrana" : "przegrana";
		return reason switch
		{
			DemoRoundEndReason.BombExploded => $"Bomba wybucha i runda jest {result}.",
			DemoRoundEndReason.BombDefused => $"Bomba rozbrojona, runda {result}.",
			DemoRoundEndReason.TimeExpired => $"Kończy się czas i runda jest {result}.",
			_ => $"{(won ? "Rywale" : "Nasza strona")} wyeliminowan{(won ? "i" : "a")}, runda {result}."
		};
	}

	/// <summary>Why there are fewer grenades than asked for; <paramref name="rounds"/> is how many of the kind were
	/// read.</summary>
	public static string NadesShortage(int matches, int found, int wanted, RoundKind kind, int rounds)
	{
		if (matches == 0)
		{
			return NoDemos;
		}

		if (rounds == 0)
		{
			return NoRounds(kind);
		}

		var needed = kind.ByFrequency()
			? $"{BestPlaysRules.FrequentNadeRounds} rundach"
			: $"{BestPlaysRules.ProNadeRounds} rundach z {BestPlaysRules.ProSeries} spotkań";
		return $"Znaleziono {found} z {wanted}. Przeszukano {rounds} {kind.ReadRounds(rounds)}. Granat musi polecieć tak samo "
			+ $"w co najmniej {needed} i dawać efekt; więcej demek pro da więcej granatów.";
	}

	/// <summary>Why there are fewer tactics than asked for; <paramref name="attacks"/> of the <paramref name="rounds"/>
	/// read got as far as going for a site.</summary>
	public static string TacticsShortage(int matches, int found, int wanted, RoundKind kind, int rounds, int attacks)
	{
		if (matches == 0)
		{
			return NoDemos;
		}

		if (rounds == 0)
		{
			return NoRounds(kind);
		}

		var needed = kind.ByFrequency()
			? $"{BestPlaysRules.FrequentTacticRounds} rundach"
			: $"{BestPlaysRules.ProTacticRounds} rundach z {BestPlaysRules.ProSeries} spotkań i wygrywać częściej niż zwykle";
		return $"Znaleziono {found} z {wanted}. Przeszukano {rounds} {kind.ReadRounds(rounds)}, atak na site był w {attacks}. "
			+ $"Zagranie musi powtórzyć się w co najmniej {needed}; więcej demek pro da więcej taktyk.";
	}

	#endregion

	#region Private Methods

	private const string NoDemos = "Brak demek pro na tej mapie. Dodaje je manager.";

	// The kind after a count of rounds that were read: "41 pistolówek", "1 rundę eco".
	private static string ReadRounds(this RoundKind kind, int count)
	{
		var rounds = Plural(count, "rundę", "rundy", "rund");
		return kind switch
		{
			RoundKind.Pistol => Plural(count, "pistolówkę", "pistolówki", "pistolówek"),
			RoundKind.Eco => $"{rounds} eco",
			RoundKind.Force => $"{rounds} force",
			RoundKind.Full => $"{rounds} full buy",
			_ => rounds
		};
	}

	private static string NoRounds(RoundKind kind) =>
		$"W demkach pro na tej mapie nie ma po tej stronie ani jednej {kind.CountedRounds(1)}. "
		+ "Potrzebne są demki pro z takimi rundami; dodaje je manager.";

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
