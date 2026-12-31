namespace HarnasHub.Application.Features.RoundModel;

/// <summary>The limits a model version has to satisfy.</summary>
public static class RoundModelThresholds
{
	/// <summary>Different matches needed before training is worth offering.</summary>
	public const int MinimumMatches = 100;

	/// <summary>Usable rounds needed before training is worth offering.</summary>
	public const int MinimumRounds = 2000;

	/// <summary>Matches the test part needs.</summary>
	public const int MinimumTestMatches = 30;

	/// <summary>Series the test part needs for a resampled interval to mean anything.</summary>
	public const int MinimumTestSeries = 5;

	/// <summary>From this many of our own matches the model is compared with the table on them; worse is a warning.</summary>
	public const int MinimumOwnTestMatches = 10;

	/// <summary>Largest accepted mean calibration error.</summary>
	public const double MaximumCalibrationError = 0.05;

	/// <summary>Training matches a map needs to get its own weight.</summary>
	public const int MinimumMatchesForMapWeight = 5;
}

/// <summary>One condition of switching a version on.</summary>
public enum GateCheck
{
	MinimumData = 0,
	MinimumTestMatches = 1,
	BeatsBaseline = 2,
	BeatsConstant = 3,
	Calibration = 4,
	OwnMatches = 5,
	NotWorseThanActive = 6
}

/// <summary>How a condition came out.</summary>
public enum GateStatus
{
	Passed = 0,
	Failed = 1,
	NotApplicable = 2,

	/// <summary>Worth knowing, but does not stop the version from being switched on.</summary>
	Warning = 3
}

/// <summary>A condition's result with a Polish explanation for the admin panel.</summary>
public record GateCriterion(GateCheck Check, GateStatus Status, string Reason);

/// <summary>Predictions between <paramref name="From"/> and <paramref name="To"/> against how often T really won.</summary>
public record CalibrationBin(double From, double To, double MeanPredicted, double Observed, double Rounds);

/// <summary>Mean log loss difference (model minus opponent, negative is better) with its 95% interval.</summary>
public record LossDifference(double Mean, double Lower, double Upper);

/// <summary>Test results of one version; a value is null when the test part held nothing to measure it on.</summary>
public record ModelEvaluation(
	int TestMatches,
	int TestOwnMatches,
	int TestRounds,
	double? ModelLogLoss,
	double? BaselineLogLoss,
	double? ConstantLogLoss,
	LossDifference? AgainstBaseline,
	LossDifference? AgainstConstant,
	double? CalibrationError,
	double? OwnModelLogLoss,
	double? OwnBaselineLogLoss,
	double? ActiveLogLoss,
	IReadOnlyList<CalibrationBin> Calibration,
	IReadOnlyList<GateCriterion> Criteria)
{
	/// <summary>Whether the version may be switched on.</summary>
	public bool Passed => Criteria.Count > 0 && Criteria.All(c => c.Status != GateStatus.Failed);
}
