#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>What one training run produced. <paramref name="Model"/> is null when there was nothing to train on;
/// <paramref name="Split"/> must be stored with the version and passed into the next run.</summary>
public record RoundModelTrainingResult(
	RoundWinModel? Model,
	DataSplit Split,
	ModelEvaluation Evaluation,
	int MatchCount,
	int RoundCount,
	IReadOnlyDictionary<MapName, int> MapMatchCounts);

/// <summary>The whole run: drop repeated games, split, pick the penalty on the training part, fit, then test.</summary>
public static class RoundModelTraining
{
	#region Private Fields

	private const int Folds = 5;
	private const double DefaultL2 = 3d;

	private static readonly double[] Penalties = [0.1, 0.3, 1d, 3d, 10d, 30d, 100d];

	#endregion

	#region Public Methods

	/// <summary>Trains on <paramref name="pro"/> demos and tests on their held-out part. CPU-bound;
	/// <paramref name="progress"/> runs from 0 to 1. <paramref name="own"/> (our matches) only checks the fitted model: it
	/// never reaches the split, the penalty, the weights or the table, and a game that is also a pro demo is taken out of
	/// the pro data. <paramref name="previous"/> is the split stored with the newest version and <paramref name="active"/>
	/// the version switched on today.</summary>
	public static RoundModelTrainingResult Run(
		IReadOnlyList<RoundModelMatch> pro,
		IReadOnlyList<RoundModelMatch> own,
		DataSplit previous,
		RoundWinModel? active,
		bool activeLearnedFromOwnMatches,
		IProgress<double>? progress,
		CancellationToken cancellationToken)
	{
		var ownKeys = own.Select(m => m.MatchKey).ToHashSet(StringComparer.Ordinal);
		var usable = Unique(pro.Where(m => !ownKeys.Contains(m.MatchKey)));
		var checking = Unique(own);

		var split = DataSplit.Create(usable, previous);
		var testKeys = split.Entries.Where(e => e.IsTest).Select(e => e.MatchKey).ToHashSet();
		var training = usable.Where(m => !testKeys.Contains(m.MatchKey)).ToList();
		var test = usable.Where(m => testKeys.Contains(m.MatchKey)).ToList();
		var roundCount = usable.Sum(m => m.Rounds.Count);

		RoundWinModel? model = null;
		if (training.Count > 0)
		{
			var l2 = SelectPenalty(training, progress, cancellationToken);
			model = Fit(training, l2, cancellationToken);
		}

		progress?.Report(0.9);
		var evaluation = ModelEvaluator.Evaluate(
			model, test, checking, active, activeLearnedFromOwnMatches, usable.Count, roundCount, cancellationToken);
		progress?.Report(1d);

		return new RoundModelTrainingResult(
			model,
			split,
			evaluation,
			usable.Count,
			roundCount,
			usable.Where(m => m.Map is not null).GroupBy(m => m.Map!.Value).ToDictionary(g => g.Key, g => g.Count()));
	}

	#endregion

	#region Private Methods

	// One entry per game, matches without a usable round left out, in an order that does not depend on the input.
	private static List<RoundModelMatch> Unique(IEnumerable<RoundModelMatch> matches) => matches
		.Where(m => m.Rounds.Count > 0)
		.GroupBy(m => m.MatchKey)
		.Select(g => g.OrderBy(m => m.PlayedAtUtc).First())
		.OrderBy(m => m.MatchKey, StringComparer.Ordinal)
		.ToList();

	// Cross-validation over whole series, using the training part only.
	private static double SelectPenalty(List<RoundModelMatch> training, IProgress<double>? progress, CancellationToken cancellationToken)
	{
		var folds = Enumerable.Range(0, Folds).Select(_ => new List<RoundModelMatch>()).ToArray();
		var series = training
			.GroupBy(m => m.SeriesKey)
			.OrderByDescending(g => g.Sum(m => m.Rounds.Count))
			.ThenBy(g => g.Key, StringComparer.Ordinal);
		foreach (var group in series)
		{
			folds.MinBy(f => f.Sum(m => m.Rounds.Count))!.AddRange(group);
		}

		var used = folds.Where(f => f.Count > 0).ToList();
		if (used.Count < 2)
		{
			return DefaultL2;
		}

		var losses = new double[Penalties.Length];
		var done = 0;
		foreach (var held in used)
		{
			var rows = Rows(used.Where(f => f != held).SelectMany(f => f).ToList());
			var heldRows = Rows(held);
			for (var i = 0; i < Penalties.Length; i++)
			{
				var weights = LogisticTrainer.Train(rows, RoundFeatures.Names.Count, Penalties[i], cancellationToken);
				foreach (var row in heldRows)
				{
					var p = Math.Clamp(weights.Predict(row.Features), 1e-6, 1d - 1e-6);
					losses[i] -= row.Weight * Math.Log(row.Label ? p : 1d - p);
				}

				progress?.Report(0.85 * ++done / (used.Count * Penalties.Length));
			}
		}

		// The larger penalty wins a tie.
		var best = losses.Length - 1;
		for (var i = losses.Length - 2; i >= 0; i--)
		{
			if (losses[i] < losses[best])
			{
				best = i;
			}
		}

		return Penalties[best];
	}

	private static RoundWinModel Fit(List<RoundModelMatch> training, double l2, CancellationToken cancellationToken) => new(
		RoundFeatures.Version,
		l2,
		LogisticTrainer.Train(Rows(training), RoundFeatures.Names.Count, l2, cancellationToken),
		FrequencyBaseline.Fit(training.SelectMany(m => m.Rounds)));

	// Decided states are left out (the rules answer them). A map seen in too few matches has its column cleared, so its
	// weight stays zero and it shares the common one.
	private static List<LogisticSample> Rows(List<RoundModelMatch> matches)
	{
		var rareColumns = Enum.GetValues<MapName>()
			.Where(map => matches.Count(m => m.Map == map) < RoundModelThresholds.MinimumMatchesForMapWeight)
			.Select(RoundFeatures.MapColumn)
			.ToList();
		var rows = new List<LogisticSample>();

		foreach (var round in matches.SelectMany(m => m.Rounds))
		{
			var states = round.Moments.Select(m => m.State).Where(s => s.DecidedTerroristWin is null).ToList();
			foreach (var state in states)
			{
				var features = RoundFeatures.Create(state);
				foreach (var column in rareColumns)
				{
					features[column] = 0d;
				}

				rows.Add(new LogisticSample(features, round.TerroristsWon, 1d / states.Count));
			}
		}

		return rows;
	}

	#endregion
}
