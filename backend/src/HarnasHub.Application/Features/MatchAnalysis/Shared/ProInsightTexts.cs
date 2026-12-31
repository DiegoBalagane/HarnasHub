#region Usings

using System.Globalization;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Our side of one measure: <paramref name="Count"/> of <paramref name="Sample"/> cases, or for seconds and
/// counts the typical <paramref name="Value"/>. <paramref name="Setup"/> is the most common setup, e.g. "2-1-2".</summary>
public record OurTeamValue(TeamMeasure Measure, MapSide Side, string Variant, int Count, int Sample, double Value, string Setup);

/// <summary>Every Polish text of the comparison with pro teams: "here it is X, for pros Y, do Z".</summary>
public static class ProInsightTexts
{
	#region Private Fields

	private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

	#endregion

	#region Public Methods

	/// <summary>Name of the comparison, e.g. "Pełny zakup na T". A measure of one side only does not name it.</summary>
	public static string Title(TeamMeasure measure, MapSide side, string variant) =>
		$"{measure.Title}{VariantText(variant)}" + (measure.Sides.Count > 1 ? $" na {side}" : "");

	/// <summary>Title of an insight: the comparison's name and our number.</summary>
	public static string Headline(OurTeamValue ours) =>
		$"{Title(ours.Measure, ours.Side, ours.Variant)}: {Short(ours)}";

	/// <summary>Our number with what it rests on, e.g. "2 z 7 (29%)".</summary>
	public static string OurText(OurTeamValue ours) => ours.Measure.Kind switch
	{
		TeamMeasureKind.Share => $"{ours.Count} z {ours.Sample} ({Percent(ours.Value)})",
		TeamMeasureKind.Seconds => $"{Seconds(ours.Value)}. sekunda",
		TeamMeasureKind.Count => Number(ours.Value),
		_ => $"{Setup(ours.Setup)} w {ours.Count} z {ours.Sample} rund"
	};

	/// <summary>The pro number with its usual range, e.g. "70% (zwykle 60–80%)".</summary>
	public static string ProText(TeamMeasure measure, ProTeamBenchmark pro)
	{
		var (low, high) = (pro.Low, pro.High);

		return measure.Kind switch
		{
			TeamMeasureKind.Share => Percent(pro.Value)
				+ (low is { } a && high is { } b ? $" (zwykle {Rounded(a * 100)}–{Percent(b)})" : ""),
			TeamMeasureKind.Seconds => $"{Seconds(pro.Value)}. sekunda"
				+ (low is { } a && high is { } b ? $" (zwykle {Seconds(a)}–{Seconds(b)})" : ""),
			TeamMeasureKind.Count => Number(pro.Value)
				+ (low is { } a && high is { } b ? $" (zwykle {Number(a)}–{Number(b)})" : ""),
			_ => $"{Setup(pro.Variant)} w {Percent(pro.Value)} rund"
		};
	}

	/// <summary>The sentences of an insight: ours first, then the pro one when there is one.</summary>
	public static string Detail(OurTeamValue ours, ProTeamBenchmark? pro, ProVerdict verdict)
	{
		var text = OurSentence(ours);
		if (pro is not null)
		{
			text += " " + ProSentence(ours.Measure, pro);
		}

		return verdict == ProVerdict.Different ? text + " Inaczej, niekoniecznie gorzej." : text;
	}

	/// <summary>What to do about it, or null when there is nothing to suggest.</summary>
	public static string? Action(TeamMeasure measure, ProVerdict verdict, double ourValue, double? proValue) => verdict switch
	{
		ProVerdict.Worse => Exercise(measure.Code),
		ProVerdict.Different when proValue is { } pro && ourValue < pro && LibraryWord(measure.Code) is { } word =>
			$"Dobierzcie brakujące {word} w bibliotece granatów.",
		_ => null
	};

	/// <summary>The drill for a measure that came out worse, or null for a neutral one.</summary>
	public static string? Exercise(string code) => code switch
	{
		TeamMeasures.FullBuy => "Rozegrajcie na sucho 2 ustalone taktyki z pełnym utility i omówcie przegrane rundy.",
		TeamMeasures.Openings => "Flash przed peekiem i kolega gotowy pomścić.",
		TeamMeasures.Advantage => "Po zdobyciu przewagi zwolnijcie i grajcie parami, bez pojedynczych peeków.",
		TeamMeasures.Comeback => "Ustalcie, kto po stracie gracza decyduje: szybkie wejście czy przegrupowanie.",
		TeamMeasures.AfterPlant => "Ustalcie pozycje po plancie na A i B i rozegrajcie sytuacje 3v3.",
		TeamMeasures.Retake => "Ćwiczcie retake 3v3: wspólne wejście i utility przed peekiem.",
		TeamMeasures.Traded => "Wchodźcie parami: druga osoba z celownikiem tam, skąd padnie strzał.",
		TeamMeasures.Alone => "Nie zajmujcie pozycji, do której nikt nie zdąży dojść.",
		TeamMeasures.UnusedNades => "Rzućcie utility przed pierwszym kontaktem, ustalcie kolejność.",
		TeamMeasures.Pistol => "Przećwiczcie po jednym ustawieniu na T i CT oraz plan na dwie kolejne rundy.",
		TeamMeasures.SecondRound => "Ustalcie plan na rundę po pistolówce: zakup, ustawienie i kto gra z przodu.",
		TeamMeasures.Force => "Ustalcie, kiedy forsujecie, i przećwiczcie jedno szybkie wejście na tani zakup.",
		TeamMeasures.Eco or TeamMeasures.SemiEco => "Na tanich rundach grajcie razem i polujcie na broń rywala.",
		TeamMeasures.AgainstEco => "Trzymajcie dystans i grajcie parami, bez pojedynczych peeków na pistolety.",
		TeamMeasures.Clutch => "Rozegrajcie sytuacje 1v2 i omówcie zarządzanie czasem, dźwiękiem i pozycją.",
		_ => null
	};

	/// <summary>A share as whole percent.</summary>
	public static string Percent(double share) => $"{Rounded(share * 100)}%";

	/// <summary>A setup as shown: "2–1–2" (A, mid, B).</summary>
	public static string Setup(string setup) => setup.Replace('-', '–');

	#endregion

	#region Private Methods

	private static string Rounded(double value) => Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", Polish);

	private static string Seconds(double value) => Rounded(value);

	private static string Number(double value) => Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.#", Polish);

	private static string Short(OurTeamValue ours) => ours.Measure.Kind switch
	{
		TeamMeasureKind.Share => $"{ours.Count} z {ours.Sample}",
		TeamMeasureKind.Seconds => $"{Seconds(ours.Value)}. sekunda",
		TeamMeasureKind.Count => Number(ours.Value),
		_ => Setup(ours.Setup)
	};

	private static string VariantText(string variant) => variant switch
	{
		"" => "",
		TeamMeasures.AfterWin => " po wygranej",
		TeamMeasures.AfterLoss => " po przegranej",
		_ => $" {variant}"
	};

	private static string? LibraryWord(string code) => code switch
	{
		TeamMeasures.EntrySmokes => "smoke'i",
		TeamMeasures.EntryFlashes => "flashe",
		TeamMeasures.EntryFire => "molotovy",
		TeamMeasures.EntryHe => "granaty HE",
		_ => null
	};

	private static string OurSentence(OurTeamValue ours)
	{
		var (x, n, side) = (ours.Count, ours.Sample, ours.Side);
		var value = ours.Measure.Kind == TeamMeasureKind.Seconds ? Seconds(ours.Value) : Number(ours.Value);

		return ours.Measure.Code switch
		{
			TeamMeasures.FullBuy => $"Na pełnym zakupie po stronie {side} wygraliście {x} z {n} rund.",
			TeamMeasures.Openings => $"Pierwszy pojedynek po stronie {side} wygraliście {x} z {n} razy.",
			TeamMeasures.Advantage => $"Po pierwszym zabójstwie po stronie {side} wygraliście {x} z {n} rund.",
			TeamMeasures.Comeback => $"Po stracie pierwszego gracza po stronie {side} wygraliście {x} z {n} rund.",
			TeamMeasures.AfterPlant => $"Po naszym plancie wygraliście {x} z {n} rund.",
			TeamMeasures.Retake => $"Odbiliście {x} z {n} bombsite'ów.",
			TeamMeasures.Traded => $"Po stronie {side} pomściliście {x} z {n} śmierci.",
			TeamMeasures.Alone => $"Po stronie {side} w {x} z {n} śmierci nikogo nie było obok.",
			TeamMeasures.UnusedNades => $"Po stronie {side} w {x} z {n} śmierci zostały co najmniej 2 granaty.",
			TeamMeasures.FirstContact => $"Pierwszego rywala zabijacie zwykle w {value}. sekundzie.",
			TeamMeasures.EntryTime => $"Na bombsite wchodzicie zwykle w {value}. sekundzie (w rundach z plantem).",
			TeamMeasures.PlantTime => $"Bombę podkładacie zwykle w {value}. sekundzie.",
			TeamMeasures.PlantRate => $"Bombę podłożyliście w {x} z {n} rund na T.",
			TeamMeasures.PlantSite => $"Na A podłożyliście {x} z {n} bomb.",
			TeamMeasures.EntrySmokes => $"Smoke'i przy wejściu na bombsite: zwykle {value}.",
			TeamMeasures.EntryFlashes => $"Flashe przy wejściu na bombsite: zwykle {value}.",
			TeamMeasures.EntryFire => $"Molotovy przy wejściu na bombsite: zwykle {value}.",
			TeamMeasures.EntryHe => $"Granaty HE przy wejściu na bombsite: zwykle {value}.",
			TeamMeasures.NadesFullBuy => $"Granaty rzucane na rundę pełnego zakupu po stronie {side}: zwykle {value}.",
			TeamMeasures.NadeDamage => $"Obrażenia z HE i ognia na rundę po stronie {side}: zwykle {value}.",
			TeamMeasures.CtSetup => $"Zaczynacie najczęściej w ustawieniu {Setup(ours.Setup)} (A, środek, B): {x} z {n} rund.",
			TeamMeasures.AwpRounds => $"AWP mieliście w {x} z {n} rund pełnego zakupu po stronie {side}.",
			_ => $"{ours.Measure.Title}{VariantText(ours.Variant)} po stronie {side}: wygrane {x} z {n}."
		};
	}

	private static string ProSentence(TeamMeasure measure, ProTeamBenchmark pro)
	{
		if (measure.Kind == TeamMeasureKind.Setup)
		{
			return $"Pro: {ProText(measure, pro)}.";
		}

		var text = ProText(measure, pro);

		return measure.Code switch
		{
			TeamMeasures.FullBuy => $"Pro wygrywają {text}.",
			TeamMeasures.Alone or TeamMeasures.UnusedNades => $"U pro {text}.",
			_ => $"Pro: {text}."
		};
	}

	#endregion
}
