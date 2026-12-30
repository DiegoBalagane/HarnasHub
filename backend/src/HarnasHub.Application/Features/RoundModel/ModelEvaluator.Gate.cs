#region Usings

using System.Globalization;
using Limits = HarnasHub.Application.Features.RoundModel.RoundModelThresholds;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>The conditions of switching a version on.</summary>
public static partial class ModelEvaluator
{
	#region Private Methods

	private static List<GateCriterion> Judge(ModelEvaluation result, int series, int matchCount, int roundCount, bool hasActive) =>
	[
		Criterion(GateCheck.MinimumData, matchCount >= Limits.MinimumMatches && roundCount >= Limits.MinimumRounds,
			$"Mecze: {matchCount} z {Limits.MinimumMatches}, rundy: {roundCount} z {Limits.MinimumRounds}."),
		Criterion(GateCheck.MinimumTestMatches, result.TestMatches >= Limits.MinimumTestMatches,
			$"Mecze w teście: {result.TestMatches} z {Limits.MinimumTestMatches}."),
		Better(GateCheck.BeatsBaseline, result.AgainstBaseline, series, "prostej tabeli"),
		Better(GateCheck.BeatsConstant, result.AgainstConstant, series, "zgadywania jednej stałej szansy"),
		result.CalibrationError is { } error
			? Criterion(GateCheck.Calibration, error <= Limits.MaximumCalibrationError,
				$"Szanse podawane przez model mylą się średnio o {Points(error)} pkt proc. (dopuszczalnie {Points(Limits.MaximumCalibrationError)}).")
			: NoData(GateCheck.Calibration),
		OwnMatches(result),
		NotWorseThanActive(result, hasActive)
	];

	private static GateCriterion Better(GateCheck check, LossDifference? difference, int series, string opponent)
	{
		if (difference is null)
		{
			return NoData(check);
		}

		if (series < Limits.MinimumTestSeries)
		{
			return Criterion(check, false, $"Za mało serii w teście: {series} z {Limits.MinimumTestSeries}.");
		}

		var passed = difference.Upper < 0d;
		return Criterion(check, passed,
			passed ? $"Model jest wyraźnie lepszy od {opponent}." : $"Model nie jest wyraźnie lepszy od {opponent}.");
	}

	private static GateCriterion OwnMatches(ModelEvaluation result)
	{
		if (result.TestOwnMatches < Limits.MinimumOwnTestMatches)
		{
			return new GateCriterion(GateCheck.OwnMatches, GateStatus.NotApplicable,
				$"Za mało naszych meczów w teście, żeby to sprawdzić: {result.TestOwnMatches} z {Limits.MinimumOwnTestMatches}.");
		}

		if (result is not { OwnModelLogLoss: { } model, OwnBaselineLogLoss: { } baseline })
		{
			return NoData(GateCheck.OwnMatches);
		}

		return Criterion(GateCheck.OwnMatches, model <= baseline,
			model <= baseline ? "Na naszych meczach model nie jest gorszy od tabeli." : "Na naszych meczach model jest gorszy od tabeli.");
	}

	private static GateCriterion NotWorseThanActive(ModelEvaluation result, bool hasActive)
	{
		if (result.ActiveLogLoss is not { } active || result.ModelLogLoss is not { } model)
		{
			return new GateCriterion(GateCheck.NotWorseThanActive, GateStatus.NotApplicable,
				hasActive ? "Włączonej wersji nie da się porównać (powstała w starszej wersji aplikacji albo brakuje danych)." : "Żadna wersja nie jest włączona.");
		}

		return Criterion(GateCheck.NotWorseThanActive, model <= active,
			model <= active ? "Nie jest gorsza od włączonej wersji." : "Jest gorsza od włączonej wersji na tym samym teście.");
	}

	private static GateCriterion Criterion(GateCheck check, bool passed, string reason) =>
		new(check, passed ? GateStatus.Passed : GateStatus.Failed, reason);

	private static GateCriterion NoData(GateCheck check) => new(check, GateStatus.Failed, "Brak danych do sprawdzenia.");

	private static string Points(double share) => (share * 100d).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');

	#endregion
}
