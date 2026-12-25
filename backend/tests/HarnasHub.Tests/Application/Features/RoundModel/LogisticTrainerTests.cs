#region Usings

using HarnasHub.Application.Features.RoundModel;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class LogisticTrainerTests
{
	[Fact]
	public void Train_RecoversKnownWeights()
	{
		var truth = new LogisticWeights(-0.4, [1.5, -2.0, 0.0]);
		var random = new Random(3);
		var samples = Enumerable.Range(0, 40000)
			.Select(_ =>
			{
				double[] x = [random.NextDouble() * 2 - 1, random.NextDouble() * 2 - 1, random.NextDouble() * 2 - 1];
				return new LogisticSample(x, random.NextDouble() < truth.Predict(x), 1d);
			})
			.ToList();

		var fitted = LogisticTrainer.Train(samples, 3, 0.01, CancellationToken.None);

		Assert.Equal(truth.Intercept, fitted.Intercept, 0.1);
		Assert.All(truth.Weights.Zip(fitted.Weights), pair => Assert.Equal(pair.First, pair.Second, 0.1));
	}

	[Fact]
	public void Train_SeparableDataStaysFinite()
	{
		var samples = new List<LogisticSample> { new([1d], true, 1d), new([-1d], false, 1d) };

		var fitted = LogisticTrainer.Train(samples, 1, 0.1, CancellationToken.None);

		Assert.True(double.IsFinite(fitted.Weights[0]));
		Assert.True(fitted.Predict([1d]) > 0.5);
	}

	[Fact]
	public void Train_StopsWhenCancelled()
	{
		var samples = new List<LogisticSample> { new([1d], true, 1d) };

		Assert.Throws<OperationCanceledException>(() => LogisticTrainer.Train(samples, 1, 1d, new CancellationToken(true)));
	}
}
