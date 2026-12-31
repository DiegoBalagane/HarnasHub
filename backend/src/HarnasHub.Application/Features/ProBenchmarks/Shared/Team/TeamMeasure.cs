#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>How the values of a measure are added up: a share of trials, a number per round, or the most common setup.</summary>
public enum TeamMeasureKind
{
	Share = 0,
	Seconds = 1,
	Count = 2,
	Setup = 3
}

/// <summary>Which way is good; a neutral measure is only ever "different".</summary>
public enum TeamMeasureDirection
{
	Neutral = 0,
	MoreIsBetter = 1,
	LessIsBetter = 2
}

/// <summary>One thing compared between our team and pro teams. <paramref name="MinimumSample"/> is what our team needs to
/// be judged (and what one pro team needs to count towards the range); <paramref name="RatedInMatch"/> is false for a
/// measure one match holds too few cases of. <paramref name="Behaviour"/> marks measures that depend less on the rival
/// than won rounds do.</summary>
public record TeamMeasure(
	string Code,
	string Title,
	IReadOnlyList<MapSide> Sides,
	TeamMeasureKind Kind,
	TeamMeasureDirection Direction,
	int MinimumSample,
	bool RatedInMatch = true,
	bool Behaviour = false);

/// <summary>Every team measure. The codes go into the database and into insight codes, so they never change.</summary>
public static class TeamMeasures
{
	#region Public Fields

	public const string FullBuy = "full-buy";
	public const string Openings = "openings";
	public const string Advantage = "advantage";
	public const string Comeback = "comeback";
	public const string AfterPlant = "after-plant";
	public const string Retake = "retake";
	public const string Traded = "traded";
	public const string Alone = "alone";
	public const string UnusedNades = "unused-nades";

	public const string Pistol = "pistol";
	public const string SecondRound = "second-round";
	public const string Force = "force";
	public const string Eco = "eco";
	public const string SemiEco = "semi-eco";
	public const string AgainstEco = "against-eco";
	public const string Clutch = "clutch";

	public const string FirstContact = "first-contact";
	public const string EntryTime = "entry-time";
	public const string PlantTime = "plant-time";
	public const string PlantRate = "plant-rate";
	public const string PlantSite = "plant-site";
	public const string EntrySmokes = "entry-smokes";
	public const string EntryFlashes = "entry-flashes";
	public const string EntryFire = "entry-fire";
	public const string EntryHe = "entry-he";
	public const string NadesFullBuy = "nades-full-buy";
	public const string NadeDamage = "nade-damage";
	public const string CtSetup = "ct-setup";
	public const string AwpRounds = "awp-rounds";

	/// <summary>Variants of <see cref="SecondRound"/>: the pistol round before it was won or lost.</summary>
	public const string AfterWin = "won";

	/// <inheritdoc cref="AfterWin"/>
	public const string AfterLoss = "lost";

	/// <summary>Rounds our team needs before a neutral measure can be called different.</summary>
	public const int NeutralMinimumSample = 6;

	#endregion

	#region Private Fields

	private static readonly MapSide[] Both = [MapSide.T, MapSide.CT];
	private static readonly MapSide[] T = [MapSide.T];
	private static readonly MapSide[] Ct = [MapSide.CT];

	#endregion

	#region Public Properties

	/// <summary>All measures in the order they are listed.</summary>
	public static IReadOnlyList<TeamMeasure> All { get; } =
	[
		Rated(FullBuy, "Pełny zakup", Both, 4),
		Rated(Openings, "Pierwsze pojedynki", Both, 4),
		Rated(Advantage, "Po pierwszym zabójstwie", Both, 4),
		Rated(Comeback, "Po stracie pierwszego gracza", Both, 4),
		Rated(AfterPlant, "Po naszym plancie", T, 4),
		Rated(Retake, "Retake'i", Ct, 4),
		Rated(Traded, "Pomszczanie", Both, 10) with { Behaviour = true },
		Rated(Alone, "Śmierci bez kolegi w pobliżu", Both, 10) with { Behaviour = true, Direction = TeamMeasureDirection.LessIsBetter },
		Rated(UnusedNades, "Śmierci z granatami w kieszeni", Both, 8) with { Behaviour = true, Direction = TeamMeasureDirection.LessIsBetter },
		MapOnly(Pistol, "Pistolówki"),
		MapOnly(SecondRound, "Runda po pistolówce"),
		MapOnly(Force, "Force buye"),
		MapOnly(Eco, "Eco"),
		MapOnly(SemiEco, "Semi-eco"),
		MapOnly(AgainstEco, "Rundy przeciw eco"),
		MapOnly(Clutch, "Clutche"),
		Neutral(FirstContact, "Pierwsze zabójstwo rywala", T, TeamMeasureKind.Seconds),
		Neutral(EntryTime, "Czas wejścia na bombsite", T, TeamMeasureKind.Seconds),
		Neutral(PlantTime, "Czas plantu", T, TeamMeasureKind.Seconds),
		Neutral(PlantRate, "Rundy z plantem", T, TeamMeasureKind.Share),
		Neutral(PlantSite, "Planty na A", T, TeamMeasureKind.Share),
		Neutral(EntrySmokes, "Smoke'i przy wejściu", T, TeamMeasureKind.Count),
		Neutral(EntryFlashes, "Flashe przy wejściu", T, TeamMeasureKind.Count),
		Neutral(EntryFire, "Molotovy przy wejściu", T, TeamMeasureKind.Count),
		Neutral(EntryHe, "HE przy wejściu", T, TeamMeasureKind.Count),
		Neutral(NadesFullBuy, "Granaty na pełnym zakupie", Both, TeamMeasureKind.Count),
		Neutral(NadeDamage, "Obrażenia z granatów", Both, TeamMeasureKind.Count),
		Neutral(CtSetup, "Ustawienie CT", Ct, TeamMeasureKind.Setup),
		Neutral(AwpRounds, "Rundy z AWP", Both, TeamMeasureKind.Share)
	];

	#endregion

	#region Public Methods

	/// <summary>The measure of a code, or null for a code of an older version.</summary>
	public static TeamMeasure? Find(string code) => All.FirstOrDefault(m => m.Code == code);

	#endregion

	#region Private Methods

	private static TeamMeasure Rated(string code, string title, MapSide[] sides, int minimum) =>
		new(code, title, sides, TeamMeasureKind.Share, TeamMeasureDirection.MoreIsBetter, minimum);

	private static TeamMeasure MapOnly(string code, string title) => Rated(code, title, Both, 8) with { RatedInMatch = false };

	private static TeamMeasure Neutral(string code, string title, MapSide[] sides, TeamMeasureKind kind) =>
		new(code, title, sides, kind, TeamMeasureDirection.Neutral, NeutralMinimumSample, Behaviour: true);

	#endregion
}
