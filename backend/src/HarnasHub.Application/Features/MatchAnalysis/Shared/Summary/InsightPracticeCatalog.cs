namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>A drill for a problem; insights sharing a <paramref name="Topic"/> lead to one exercise.</summary>
public record InsightPractice(string Topic, string Title, string Exercise);

/// <summary>The exercises behind the rule codes. Lost eco and semi-eco rounds are expected, so they have none.</summary>
public static class InsightPracticeCatalog
{
	#region Private Fields

	private static readonly InsightPractice Openings = new(
		"openings", "Pierwsze pojedynki", "Ćwiczcie otwarcia w parach: flash przed peekiem i kolega gotowy do trade'u.");

	private static readonly IReadOnlyDictionary<string, InsightPractice> Entries = new Dictionary<string, InsightPractice>(StringComparer.Ordinal)
	{
		["buy-full"] = new("full-buy", "Rundy na pełnym zakupie",
			"Rozegrajcie na sucho 2 ustalone taktyki z pełnym utility i omówcie przegrane rundy."),
		["buy-force"] = new("force-buy", "Force buye",
			"Ustalcie, kiedy forsujecie, i przećwiczcie jedno szybkie wejście na tani zakup."),
		["pistols"] = new("pistols", "Pistolówki",
			"Przećwiczcie po jednym ustawieniu na T i CT oraz plan na dwie kolejne rundy."),
		["opening-zone"] = Openings,
		["opening-t"] = Openings,
		["opening-ct"] = Openings,
		["post-plant"] = new("post-plant", "Gra po plancie",
			"Ustalcie pozycje po plancie na A i B i rozegrajcie sytuacje 3v3."),
		["retakes"] = new("retakes", "Retake'i",
			"Ćwiczcie retake 3v3 na oba bombsite'y: wspólne wejście i utility przed peekiem."),
		["anti-eco"] = new("anti-eco", "Rundy przeciw eco",
			"Trzymajcie dystans i grajcie parami, bez pojedynczych peeków na pistolety."),
		["trades"] = new("trades", "Pomszczanie",
			"Ćwiczcie wejścia parami: druga osoba w zasięgu i z celownikiem tam, skąd padnie strzał."),
		["clutches"] = new("clutches", "Clutche",
			"Rozegrajcie sytuacje 1v2 i omówcie zarządzanie czasem, dźwiękiem i pozycją."),
		["entry-player"] = Openings
	};

	#endregion

	#region Public Methods

	/// <summary>The exercise for an insight code, or null when the type has none.</summary>
	public static InsightPractice? Find(string code) => Entries.GetValueOrDefault(code);

	#endregion
}
