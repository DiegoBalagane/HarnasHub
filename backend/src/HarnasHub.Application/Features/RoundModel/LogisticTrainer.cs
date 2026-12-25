namespace HarnasHub.Application.Features.RoundModel;

/// <summary>One training row. <paramref name="Weight"/> is the row's share of its round, so each round counts once.</summary>
public record LogisticSample(double[] Features, bool Label, double Weight);

/// <summary>Fitted logistic regression.</summary>
public record LogisticWeights(double Intercept, double[] Weights)
{
	/// <summary>Probability of the positive label.</summary>
	public double Predict(double[] features)
	{
		var z = Intercept;
		for (var i = 0; i < Weights.Length; i++)
		{
			z += Weights[i] * features[i];
		}

		return 1d / (1d + Math.Exp(-z));
	}
}

/// <summary>L2-regularised logistic regression fitted with Newton's method: deterministic, no random start, no learning
/// rate. The intercept is not penalised.</summary>
public static class LogisticTrainer
{
	#region Private Fields

	private const int MaxIterations = 50;
	private const double Tolerance = 1e-9;

	#endregion

	#region Public Methods

	/// <summary>Minimises weighted log loss + <paramref name="l2"/>/2 · |w|². <paramref name="l2"/> must be positive.</summary>
	public static LogisticWeights Train(IReadOnlyList<LogisticSample> samples, int featureCount, double l2, CancellationToken cancellationToken)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(l2);

		// Position 0 holds the intercept.
		var size = featureCount + 1;
		var weights = new double[size];
		var loss = Loss(samples, weights, l2);

		for (var iteration = 0; iteration < MaxIterations; iteration++)
		{
			cancellationToken.ThrowIfCancellationRequested();
			var step = NewtonStep(samples, weights, l2);

			var scale = 1d;
			var candidate = new double[size];
			double candidateLoss;
			do
			{
				for (var i = 0; i < size; i++)
				{
					candidate[i] = weights[i] - scale * step[i];
				}

				candidateLoss = Loss(samples, candidate, l2);
				scale /= 2d;
			}
			while (candidateLoss > loss && scale > 1e-6);

			if (candidateLoss > loss)
			{
				break;
			}

			var improvement = loss - candidateLoss;
			(weights, loss) = (candidate, candidateLoss);
			if (improvement < Tolerance * (1d + loss))
			{
				break;
			}
		}

		return new LogisticWeights(weights[0], weights[1..]);
	}

	#endregion

	#region Private Methods

	private static double Linear(double[] features, double[] weights)
	{
		var z = weights[0];
		for (var i = 0; i < features.Length; i++)
		{
			z += weights[i + 1] * features[i];
		}

		return z;
	}

	private static double Loss(IReadOnlyList<LogisticSample> samples, double[] weights, double l2)
	{
		var loss = 0d;
		foreach (var sample in samples)
		{
			var z = Linear(sample.Features, weights);
			// log(1 + e^z) - label*z, written so large |z| cannot overflow.
			loss += sample.Weight * (Math.Max(z, 0d) - (sample.Label ? z : 0d) + Math.Log(1d + Math.Exp(-Math.Abs(z))));
		}

		for (var i = 1; i < weights.Length; i++)
		{
			loss += l2 / 2d * weights[i] * weights[i];
		}

		return loss;
	}

	private static double[] NewtonStep(IReadOnlyList<LogisticSample> samples, double[] weights, double l2)
	{
		var size = weights.Length;
		var gradient = new double[size];
		var hessian = new double[size, size];
		var row = new double[size];
		row[0] = 1d;

		foreach (var sample in samples)
		{
			sample.Features.CopyTo(row, 1);
			var p = 1d / (1d + Math.Exp(-Linear(sample.Features, weights)));
			var error = sample.Weight * (p - (sample.Label ? 1d : 0d));
			var curvature = sample.Weight * p * (1d - p);
			for (var i = 0; i < size; i++)
			{
				if (row[i] == 0d)
				{
					continue;
				}

				gradient[i] += error * row[i];
				var factor = curvature * row[i];
				for (var j = 0; j <= i; j++)
				{
					hessian[i, j] += factor * row[j];
				}
			}
		}

		hessian[0, 0] += 1e-9;
		for (var i = 1; i < size; i++)
		{
			gradient[i] += l2 * weights[i];
			hessian[i, i] += l2;
		}

		return SolveCholesky(hessian, gradient);
	}

	// Solves H·x = g for a symmetric positive definite H given by its lower triangle.
	private static double[] SolveCholesky(double[,] matrix, double[] vector)
	{
		var size = vector.Length;
		var lower = new double[size, size];
		for (var i = 0; i < size; i++)
		{
			for (var j = 0; j <= i; j++)
			{
				var sum = matrix[i, j];
				for (var k = 0; k < j; k++)
				{
					sum -= lower[i, k] * lower[j, k];
				}

				lower[i, j] = i == j ? Math.Sqrt(Math.Max(sum, 1e-12)) : sum / lower[j, j];
			}
		}

		var x = (double[])vector.Clone();
		for (var i = 0; i < size; i++)
		{
			for (var k = 0; k < i; k++)
			{
				x[i] -= lower[i, k] * x[k];
			}

			x[i] /= lower[i, i];
		}

		for (var i = size - 1; i >= 0; i--)
		{
			for (var k = i + 1; k < size; k++)
			{
				x[i] -= lower[k, i] * x[k];
			}

			x[i] /= lower[i, i];
		}

		return x;
	}

	#endregion
}
