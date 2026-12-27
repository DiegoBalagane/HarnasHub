#region Usings

using System.Globalization;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Polish texts of the results. They describe what happened in rounds and never claim a cause.</summary>
public static class PlayTexts
{
	#region Public Methods

	/// <summary>Zone name of a radar point, or null.</summary>
	public static string? Zone(MapName? map, float? x, float? y) => MapZones.Find(map, x, y)?.Name;

	/// <summary>"Smoke: A Main → CT", or the type and time when a zone is unknown.</summary>
	public static string NadeTitle(GrenadeType type, string? from, string? to, float second) => (from, to) switch
	{
		({ } a, { } b) => $"{DemoNadeFormatter.Label(type)}: {a} → {b}",
		(null, { } b) => $"{DemoNadeFormatter.Label(type)}: {b} · {DemoNadeFormatter.FormatTime(second)}",
		_ => $"{DemoNadeFormatter.Label(type)} · {DemoNadeFormatter.FormatTime(second)}"
	};

	/// <summary>Sample, source and, with a lineup, the approximate console commands.</summary>
	public static string NadeDescription(PlaySource source, int rounds, int series, double change, LineupDto? lineup)
	{
		var text = $"{Sample(source, rounds, series)} W rundach z tym granatem szansa rosła o {Points(change)} p.p. bardziej niż po przeciętnym rzucie.";
		return lineup is null ? text : $"{text} {Setup(lineup)}";
	}

	/// <summary>Description of one grenade inside a tactic.</summary>
	public static string TacticNadeDescription(float second, LineupDto? lineup)
	{
		var text = $"Typowy czas rzutu {DemoNadeFormatter.FormatTime(second)}.";
		return lineup is null ? text : $"{text} {Setup(lineup)}";
	}

	/// <summary>"Atak na A (0:45): 4 granaty".</summary>
	public static string TacticName(MapSide side, string? site, float second, int grenades)
	{
		var what = side == MapSide.CT ? "Obrona" : site is null ? "Atak" : $"Atak na {site}";
		return $"{what} ({DemoNadeFormatter.FormatTime(second)}): {grenades} {Plural(grenades, "granat", "granaty", "granatów")}";
	}

	/// <summary>Sample and how the set's rounds went against the situation they started from.</summary>
	public static string TacticNote(PlaySource source, int rounds, int series, double difference) =>
		$"{Sample(source, rounds, series)} W rundach z tym zestawem wygrane były o {Points(difference)} p.p. częstsze niż wynikało z sytuacji na początku okna.";

	/// <summary>Why there are fewer results than asked for.</summary>
	public static string Shortage(PlaySource source, int matches, int found, int wanted, int rounds, string what) => matches == 0
		? source == PlaySource.Pro ? "Brak demek pro na tej mapie." : "Brak naszych meczów z demką na tej mapie."
		: $"Znaleziono {found} z {wanted}: za mało powtarzających się {what} z dodatnim wynikiem (potrzeba co najmniej {rounds} "
			+ $"{Plural(rounds, "rundy", "rund", "rund")} i {(source == PlaySource.Pro ? $"{BestPlaysRules.ProSeries} serii" : $"{BestPlaysRules.OwnMatches} meczów")}).";

	#endregion

	#region Private Methods

	private static string Sample(PlaySource source, int rounds, int series) =>
		$"{(source == PlaySource.Pro ? "Demki pro" : "Nasze mecze")}: {rounds} {Plural(rounds, "runda", "rundy", "rund")}, "
		+ $"{series} {Plural(series, "seria", "serie", "serii")}.";

	// Whether setpos takes feet or eye height is unverified, hence "approximate".
	private static string Setup(LineupDto lineup)
	{
		var movement = lineup.Movement switch
		{
			ThrowMovement.Jumping => "z wyskoku",
			ThrowMovement.Running => "w biegu",
			ThrowMovement.Walking => "w marszu",
			_ => "stojąc"
		};
		return string.Create(CultureInfo.InvariantCulture,
			$"Ustawienie przybliżone ({movement}{(lineup.Crouched ? ", w kucki" : string.Empty)}): setpos {lineup.X:0} {lineup.Y:0} {lineup.Z:0}; setang {lineup.Pitch:0.0} {lineup.Yaw:0.0} 0");
	}

	private static string Points(double fraction) =>
		(fraction * 100).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');

	private static string Plural(int count, string one, string few, string many) =>
		count == 1 ? one
		: count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? few
		: many;

	#endregion
}
