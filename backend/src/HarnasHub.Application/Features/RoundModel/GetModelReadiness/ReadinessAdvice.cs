#region Usings

using Limits = HarnasHub.Application.Features.RoundModel.RoundModelThresholds;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetModelReadiness;

/// <summary>The Polish texts that say what to do about a failed condition and what the next step is.</summary>
public static class ReadinessAdvice
{
	#region Private Fields

	// Roughly the share of matches that ends up in the test part.
	private const double TestShare = 0.3;

	private const string TooFewSeries = "Za mało serii";

	#endregion

	#region Public Methods

	/// <summary>What to do about one failed condition of <paramref name="evaluation"/>.</summary>
	public static string For(GateCriterion criterion, ModelEvaluation evaluation, ReadinessCountDto matches, ReadinessCountDto rounds) =>
		criterion.Check switch
		{
			GateCheck.MinimumData => matches.Missing > 0 || rounds.Missing > 0
				? $"{Shortfall(matches, rounds)}."
				: "Danych już wystarczy — wytrenuj model ponownie.",
			GateCheck.MinimumTestMatches =>
				$"Dodaj jeszcze około {MoreForTest(evaluation.TestMatches)} meczów. Do testu trafia ok. 30% wszystkich.",
			GateCheck.BeatsBaseline or GateCheck.BeatsConstant => criterion.Reason.StartsWith(TooFewSeries, StringComparison.Ordinal)
				? "Dodaj mecze różnych drużyn."
				: "Dodaj więcej demek; ponowny trening na tych samych danych da ten sam wynik.",
			GateCheck.Calibration => "Dodaj więcej demek, najlepiej z map, których jest najmniej.",
			// Only an older version can have failed on this; today our matches are never a condition.
			GateCheck.OwnMatches => "Wytrenuj model ponownie — nasze mecze służą teraz tylko do sprawdzenia.",
			_ => "Zostaw włączoną wersję."
		};

	/// <summary>One sentence about what to do now; <paramref name="version"/> is the version it talks about.</summary>
	public static string NextStep(ReadinessStage stage, ReadinessCountDto matches, ReadinessCountDto rounds, int? version) => stage switch
	{
		ReadinessStage.StorageMissing => "Skonfiguruj magazyn plików na serwerze — bez niego nie da się wgrać demek ani trenować.",
		ReadinessStage.CollectingData => $"{Shortfall(matches, rounds)} — dodaj demki w zakładce „Demki pro”.",
		ReadinessStage.ReadyToTrain => "Danych wystarczy — kliknij „Trenuj model”.",
		ReadinessStage.Training => "Trening trwa — poczekaj na wynik.",
		ReadinessStage.GateFailed => $"Wersja {version} nie spełnia warunków — zrób to, co opisano niżej, i wytrenuj ponownie.",
		ReadinessStage.ReadyToActivate => $"Włącz wersję {version} na liście wersji niżej.",
		ReadinessStage.Active => "Model działa — trener sprawdza w meczu kluczowe momenty i udostępnia je zawodnikom.",
		_ => "Włączonej wersji nie da się już użyć — wytrenuj i włącz nową."
	};

	#endregion

	#region Private Methods

	private static string Shortfall(ReadinessCountDto matches, ReadinessCountDto rounds) =>
		(matches.Missing, rounds.Missing) switch
		{
			( > 0, > 0) => $"Brakuje meczów: {matches.Missing}, rund: {rounds.Missing}",
			( > 0, _) => $"Brakuje meczów: {matches.Missing}",
			_ => $"Brakuje rund: {rounds.Missing}"
		};

	private static int MoreForTest(int testMatches) =>
		(int)Math.Ceiling(Math.Max(0, Limits.MinimumTestMatches - testMatches) / TestShare);

	#endregion
}
