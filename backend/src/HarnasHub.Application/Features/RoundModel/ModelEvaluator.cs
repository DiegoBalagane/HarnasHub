namespace HarnasHub.Application.Features.RoundModel;

/// <summary>Measures a candidate model on the test matches and decides whether it may be switched on.</summary>
public static partial class ModelEvaluator
{
	#region Private Fields

	private const int Resamples = 2000;
	private const int Seed = 20261225;
	private const int Bins = 10;

	// Keeps a confidently wrong prediction from giving an infinite loss.
	private const double Clip = 1e-6;

	#endregion

	#region Public Methods

	/// <summary>Scores <paramref name="model"/> (null when there was nothing to train on) on the pro <paramref name="test"/>
	/// matches, and separately on all of <paramref name="own"/>. <paramref name="matchCount"/> and
	/// <paramref name="roundCount"/> describe all the pro data, both parts.</summary>
	public static ModelEvaluation Evaluate(
		RoundWinModel? model,
		IReadOnlyList<RoundModelMatch> test,
		IReadOnlyList<RoundModelMatch> own,
		RoundWinModel? active,
		bool activeLearnedFromOwnMatches,
		int matchCount,
		int roundCount,
		CancellationToken cancellationToken)
	{
		var activeUsable = active is { IsCompatible: true } ? active : null;
		var rounds = model is null ? [] : Score(model, activeUsable, test, cancellationToken);
		var ownRounds = model is null ? [] : Score(model, null, own, cancellationToken);

		var result = new ModelEvaluation(
			test.Count,
			own.Count,
			rounds.Count,
			Mean(rounds, r => r.Model),
			Mean(rounds, r => r.Baseline),
			Mean(rounds, r => r.Constant),
			Difference(rounds, r => r.Model - r.Baseline, cancellationToken),
			Difference(rounds, r => r.Model - r.Constant, cancellationToken),
			null,
			Mean(ownRounds, r => r.Model),
			Mean(ownRounds, r => r.Baseline),
			activeUsable is null ? null : Mean(rounds, r => r.Active),
			Calibrate(rounds),
			[]);

		result = result with { CalibrationError = CalibrationError(result.Calibration) };
		var series = rounds.Select(r => r.SeriesKey).Distinct().Count();

		return result with
		{
			Criteria = Judge(result, series, matchCount, roundCount, active is not null, activeLearnedFromOwnMatches)
		};
	}

	#endregion

	#region Private Methods

	// One entry per round: each value is the mean loss over its undecided states, so every round counts once.
	private static List<ScoredRound> Score(RoundWinModel model, RoundWinModel? active, IReadOnlyList<RoundModelMatch> test, CancellationToken cancellationToken)
	{
		var rounds = new List<ScoredRound>();
		foreach (var match in test)
		{
			cancellationToken.ThrowIfCancellationRequested();
			foreach (var round in match.Rounds)
			{
				var states = round.Moments.Select(m => m.State).Where(s => s.DecidedTerroristWin is null).ToList();
				if (states.Count == 0)
				{
					continue;
				}

				var won = round.TerroristsWon;
				var predictions = states.Select(model.PredictTerroristWin).ToList();
				rounds.Add(new ScoredRound(
					match.SeriesKey,
					won,
					predictions,
					predictions.Average(p => Loss(p, won)),
					states.Average(s => Loss(model.Baseline.Predict(s), won)),
					Loss(model.Baseline.OverallRate, won),
					active is null ? 0d : states.Average(s => Loss(active.PredictTerroristWin(s), won))));
			}
		}

		return rounds;
	}

	private static double Loss(double predicted, bool won)
	{
		var p = Math.Clamp(predicted, Clip, 1d - Clip);
		return -Math.Log(won ? p : 1d - p);
	}

	private static double? Mean(List<ScoredRound> rounds, Func<ScoredRound, double> value) =>
		rounds.Count == 0 ? null : rounds.Average(value);

	// Whole series are resampled, because rounds of one series are not independent of each other.
	private static LossDifference? Difference(List<ScoredRound> rounds, Func<ScoredRound, double> value, CancellationToken cancellationToken)
	{
		if (rounds.Count == 0)
		{
			return null;
		}

		var series = rounds
			.GroupBy(r => r.SeriesKey)
			.OrderBy(g => g.Key, StringComparer.Ordinal)
			.Select(g => (Sum: g.Sum(value), Count: g.Count()))
			.ToArray();
		var random = new Random(Seed);
		var means = new double[Resamples];

		for (var i = 0; i < Resamples; i++)
		{
			cancellationToken.ThrowIfCancellationRequested();
			double sum = 0d;
			var count = 0;
			for (var j = 0; j < series.Length; j++)
			{
				var picked = series[random.Next(series.Length)];
				sum += picked.Sum;
				count += picked.Count;
			}

			means[i] = sum / count;
		}

		Array.Sort(means);
		return new LossDifference(rounds.Average(value), means[(int)(Resamples * 0.025)], means[(int)(Resamples * 0.975) - 1]);
	}

	private static List<CalibrationBin> Calibrate(List<ScoredRound> rounds) =>
		rounds
			.SelectMany(r => r.Predictions.Select(p => (Predicted: p, r.Won, Weight: 1d / r.Predictions.Count)))
			.GroupBy(x => Math.Min((int)(x.Predicted * Bins), Bins - 1))
			.OrderBy(g => g.Key)
			.Select(g =>
			{
				var weight = g.Sum(x => x.Weight);
				return new CalibrationBin(
					(double)g.Key / Bins,
					(double)(g.Key + 1) / Bins,
					g.Sum(x => x.Predicted * x.Weight) / weight,
					g.Sum(x => x.Won ? x.Weight : 0d) / weight,
					weight);
			})
			.ToList();

	private static double? CalibrationError(IReadOnlyList<CalibrationBin> bins) => bins.Count == 0
		? null
		: bins.Sum(b => Math.Abs(b.MeanPredicted - b.Observed) * b.Rounds) / bins.Sum(b => b.Rounds);

	#endregion

	#region Private Types

	private sealed record ScoredRound(
		string SeriesKey,
		bool Won,
		List<double> Predictions,
		double Model,
		double Baseline,
		double Constant,
		double Active);

	#endregion
}
