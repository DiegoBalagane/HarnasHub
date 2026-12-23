#region Usings

using System.Globalization;
using System.Text;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Writes the scores as a Markdown table.</summary>
public static class EvalReport
{
	#region Public Methods

	/// <summary>The report of one set: ratings already in the export, then the tested configurations.</summary>
	public static string Render(string set, IReadOnlyList<TestSetMatchDto> matches, IReadOnlyList<EvalScore> scores, JudgeAgreement agreement)
	{
		var text = new StringBuilder();
		text.AppendLine($"# Ewaluacja wniosków AI: {set} ({matches.Count} meczów)").AppendLine();

		var ratings = matches.SelectMany(m => m.Ratings).ToLookup(r => r.Code == "ai-finding");
		text.AppendLine("Oceny z eksportu (wnioski pokazane w aplikacji):").AppendLine();
		text.AppendLine($"- AI: {Share(ratings[true])}");
		text.AppendLine($"- reguły: {Share(ratings[false])}");
		text.AppendLine($"- uwagi dopisane przez trenera: {matches.Sum(m => m.Missed.Count)}").AppendLine();

		if (scores.Count == 0)
		{
			return text.AppendLine("Brak wyników modeli. Uruchom estimate, a po zgodzie na koszt run.").ToString();
		}

		text.AppendLine(agreement.Compared == 0
			? "**Sędzia niesprawdzony:** brak wniosków ocenionych i przez trenera, i przez sędziego."
			: $"Zgodność sędziego z trenerem (trafny / nietrafny): {Percent(agreement.Agreed, agreement.Compared)} na {agreement.Compared} wnioskach; "
				+ $"zbyt łagodny: {agreement.TooLenient}, zbyt surowy: {agreement.TooStrict}.").AppendLine();
		text.AppendLine($"Porównanie na {scores[0].Matches} meczach, na które odpowiedziały wszystkie konfiguracje.").AppendLine();
		text.AppendLine("| Konfiguracja | Awarie | Wnioski | Ocenione (trener) | Trafne (95%) | Zmyślone: dowody / ocena | Liczby do sprawdzenia | Pominięte uwagi | USD / mecz |");
		text.AppendLine("|---|---|---|---|---|---|---|---|---|");
		foreach (var s in scores)
		{
			text.AppendLine($"| {s.Config} | {s.Failures} | {s.Findings} | {s.Judged} ({s.JudgedByCoach}) | {Percent(s.Accurate, s.Judged)} "
				+ $"| {s.FabricatedEvidence} / {(s.Judged == s.Findings ? s.FabricatedByReview : "—")} | {s.WithNumbersToCheck} "
				+ $"| {(s.Missed is { } missed ? $"{missed} / {s.CoachNotes}" : "—")} | {s.UsdPerMatch.ToString("0.0000", CultureInfo.InvariantCulture)} |");
		}

		return text.AppendLine().AppendLine("„—” = nie wszystkie wnioski są ocenione.").ToString();
	}

	/// <summary>95% Wilson interval of a share, in percent.</summary>
	public static (double Low, double High) Wilson(int hits, int total)
	{
		const double z = 1.96;
		var p = (double)hits / total;
		var scale = 1 + z * z / total;
		var centre = (p + z * z / (2 * total)) / scale;
		var half = z * Math.Sqrt(p * (1 - p) / total + z * z / (4.0 * total * total)) / scale;
		return (100 * (centre - half), 100 * (centre + half));
	}

	#endregion

	#region Private Methods

	private static string Share(IEnumerable<TestSetRatingDto> ratings)
	{
		var list = ratings.ToList();
		return $"{list.Count} ocen, trafne {Percent(list.Count(r => r.Verdict == InsightVerdict.Accurate), list.Count)}";
	}

	private static string Percent(int hits, int total)
	{
		if (total == 0)
		{
			return "—";
		}

		var (low, high) = Wilson(hits, total);
		return string.Create(CultureInfo.InvariantCulture, $"{100.0 * hits / total:0}% ({low:0}–{high:0}%)");
	}

	#endregion
}
