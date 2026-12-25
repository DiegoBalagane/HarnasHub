#region Usings

using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class RoundModelTrainingTests
{
	// One run on enough data, shared because training it repeatedly would only slow the suite.
	private static readonly List<RoundModelMatch> Data = SyntheticMatches.Create(140, ownEvery: 3);
	private static readonly Lazy<RoundModelTrainingResult> Trained = new(() => Run(Data));

	[Fact]
	public void Run_RealSignalPassesEveryCriterion()
	{
		var result = Trained.Value;

		Assert.All(result.Evaluation.Criteria, c => Assert.NotEqual(GateStatus.Failed, c.Status));
		Assert.True(result.Evaluation.Passed);
		Assert.True(result.Evaluation.TestOwnMatches >= RoundModelThresholds.MinimumOwnTestMatches);
		Assert.Equal((140, 3360), (result.MatchCount, result.RoundCount));
		Assert.Equal(42, result.Evaluation.TestMatches);
	}

	[Fact]
	public void Run_RandomLabelsDoNotPass()
	{
		var result = Run(SyntheticMatches.Create(140, randomLabels: true));

		Assert.False(result.Evaluation.Passed);
		Assert.Equal(GateStatus.Failed, Status(result, GateCheck.BeatsConstant));
	}

	[Fact]
	public void Run_IsDeterministicWhateverTheInputOrder()
	{
		var again = Run(Data.AsEnumerable().Reverse().ToList());

		Assert.Equal(Trained.Value.Model!.ToJson(), again.Model!.ToJson());
		Assert.Equal(Trained.Value.Evaluation.AgainstBaseline, again.Evaluation.AgainstBaseline);
	}

	[Fact]
	public void Model_AndTableSurviveJsonWithTheSamePredictions()
	{
		var model = Trained.Value.Model!;
		var loaded = RoundWinModel.FromJson(model.ToJson());

		Assert.False(loaded.IsError);
		Assert.All(Data[0].Rounds.SelectMany(r => r.Moments), m =>
		{
			Assert.Equal(model.PredictTerroristWin(m.State), loaded.Value.PredictTerroristWin(m.State));
			Assert.Equal(model.Baseline.Predict(m.State), loaded.Value.Baseline.Predict(m.State));
		});
	}

	[Fact]
	public void Model_OfAnotherFeatureVersionIsRejected()
	{
		var other = Trained.Value.Model! with { FeatureVersion = RoundFeatures.Version + 1 };

		Assert.Equal("RoundModel.FeatureVersionMismatch", RoundWinModel.FromJson(other.ToJson()).FirstError.Code);
		Assert.Equal("RoundModel.InvalidModel", RoundWinModel.FromJson("{}").FirstError.Code);
		Assert.Throws<InvalidOperationException>(() => other.PredictTerroristWin(Data[0].Rounds[0].Moments[0].State));
		Assert.Equal(GateStatus.NotApplicable, Status(Run(Data, other), GateCheck.NotWorseThanActive));
	}

	[Fact]
	public void Run_ComparesWithTheActiveVersion()
	{
		var model = Trained.Value.Model!;
		var broken = model with { Weights = new LogisticWeights(3d, new double[RoundFeatures.Names.Count]) };

		Assert.Equal(GateStatus.Passed, Status(Run(Data, broken), GateCheck.NotWorseThanActive));
		Assert.Equal(GateStatus.Passed, Status(Run(Data, model), GateCheck.NotWorseThanActive));
		Assert.Equal(GateStatus.NotApplicable, Status(Trained.Value, GateCheck.NotWorseThanActive));
	}

	[Fact]
	public void Run_FailsWhenTheModelIsWorseThanTheTableOnOurMatches()
	{
		// Our matches in the test part go against everything the model learned; training data stays the same.
		var split = Trained.Value.Split;
		var data = Data
			.Select(m => m.IsOwn && split.IsTest(m.MatchKey)
				? m with { Rounds = m.Rounds.Select(r => r with { TerroristsWon = !r.TerroristsWon }).ToList() }
				: m)
			.ToList();

		var result = Run(data);

		Assert.Equal(GateStatus.Failed, Status(result, GateCheck.OwnMatches));
		Assert.False(result.Evaluation.Passed);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(8)]
	public void Run_TooLittleDataExplainsTheRefusal(int matches)
	{
		var result = Run(SyntheticMatches.Create(matches));

		Assert.False(result.Evaluation.Passed);
		Assert.Equal(GateStatus.Failed, Status(result, GateCheck.MinimumData));
		Assert.Equal(GateStatus.Failed, Status(result, GateCheck.MinimumTestMatches));
		Assert.Equal(Enum.GetValues<GateCheck>().Length, result.Evaluation.Criteria.Count);
		Assert.All(result.Evaluation.Criteria, c => Assert.NotEmpty(c.Reason));
		// The result is stored as JSON, so it must not hold NaN.
		System.Text.Json.JsonSerializer.Serialize(result.Evaluation);
	}

	[Fact]
	public void Run_CountsARepeatedGameOnceAsOurs()
	{
		var matches = SyntheticMatches.Create(10);
		var ours = matches[0] with { IsOwn = true };

		var result = Run([.. matches, ours]);

		Assert.Equal((10, 1), (result.MatchCount, result.OwnMatchCount));
	}

	[Fact]
	public void Run_GivesAMapItsOwnWeightOnlyWithEnoughMatches()
	{
		var matches = SyntheticMatches.Create(30)
			.Select((m, i) => i == 0 ? m with { Map = MapName.Cache } : m)
			.ToList();

		var weights = Run(matches).Model!.Weights.Weights;

		Assert.Equal(0d, weights[RoundFeatures.MapColumn(MapName.Cache)]);
		Assert.NotEqual(0d, weights[RoundFeatures.MapColumn(MapName.Mirage)]);
	}

	[Fact]
	public void Run_ReportsProgressAndStopsWhenCancelled()
	{
		var seen = new List<double>();
		var matches = SyntheticMatches.Create(10);

		RoundModelTraining.Run(matches, DataSplit.Empty, null, new Recorder(seen), CancellationToken.None);

		Assert.Equal(seen.Order(), seen);
		Assert.Equal(1d, seen[^1]);
		Assert.Throws<OperationCanceledException>(
			() => RoundModelTraining.Run(matches, DataSplit.Empty, null, null, new CancellationToken(true)));
	}

	private static RoundModelTrainingResult Run(List<RoundModelMatch> matches, RoundWinModel? active = null) =>
		RoundModelTraining.Run(matches, DataSplit.Empty, active, null, CancellationToken.None);

	private static GateStatus Status(RoundModelTrainingResult result, GateCheck check) =>
		result.Evaluation.Criteria.Single(c => c.Check == check).Status;

	// Progress<T> posts to another thread; this records in place.
	private sealed class Recorder(List<double> seen) : IProgress<double>
	{
		public void Report(double value) => seen.Add(value);
	}
}
