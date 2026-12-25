#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Application.Features.OpponentReport.Ai;
using HarnasHub.InsightEval;
using Xunit;

#endregion

namespace HarnasHub.Tests.Tools.InsightEval;

public sealed class InsightEvalTests : IDisposable
{
	#region Private Fields

	private const string Model = "claude-haiku-5-5";

	private static readonly AiFindingDraft Good = new("P1", "improve", "W tym meczu 3 z 4 śmierci bez wsparcia.", ["IsolatedDeaths:CT"], [2], "low");

	private static readonly AiMatchInput Input = new("Mirage",
	[
		new AiPlayerInput("P1",
			[new AiMetricInput("IsolatedDeaths:CT", 3, 4, 40)],
			[new AiRoundFact(2, "CT", false, "Full", 1, 0, false, true, true, 17, "A", false, false)])
	]);

	private readonly string _root = Directory.CreateTempSubdirectory("insight-eval-").FullName;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public void Dispose() => Directory.Delete(_root, recursive: true);

	[Fact]
	public void Split_holds_out_the_newest_matches_and_skips_those_without_model_data()
	{
		var split = EvalWorkspace.CreateSplit(new InsightTestSetDto(2, [Match(1), Match(2) with { AiInput = null }, .. Enumerable.Range(3, 9).Select(i => Match(i))]));

		Assert.Equal(["match-009", "match-010", "match-011"], split.Holdout);
		Assert.Equal(7, split.Dev.Count);
		Assert.Equal(["match-002"], split.Unusable);
	}

	[Fact]
	public void Adding_newer_matches_never_moves_a_tuning_match_to_the_held_out_set()
	{
		for (var count = 2; count < 40; count++)
		{
			var before = EvalWorkspace.CreateSplit(new InsightTestSetDto(2, Enumerable.Range(1, count).Select(i => Match(i)).ToList()));
			var after = EvalWorkspace.CreateSplit(new InsightTestSetDto(2, Enumerable.Range(1, count + 1).Select(i => Match(i)).ToList()));
			Assert.Empty(before.Dev.Intersect(after.Holdout));
		}
	}

	[Fact]
	public void An_export_without_model_data_is_refused()
	{
		var error = Assert.Throws<EvalInputException>(() =>
			EvalWorkspace.CreateSplit(new InsightTestSetDto(1, [Match(1) with { AiInput = null }])));

		Assert.Contains("pobrać ponownie", error.Message);
	}

	[Fact]
	public void A_work_folder_keeps_its_first_split()
	{
		CreateWorkspace(4);

		Assert.Throws<EvalInputException>(() => CreateWorkspace(5));
	}

	[Theory]
	[InlineData("P1", "IsolatedDeaths:CT", 2, false)]
	[InlineData("P9", "IsolatedDeaths:CT", 2, true)]
	[InlineData("P1", "Kast:CT", 2, true)]
	[InlineData("P1", "IsolatedDeaths:CT", 3, true)]
	public void A_finding_citing_anything_outside_the_data_is_fabricated(string player, string metric, int round, bool expected)
	{
		Assert.Equal(expected, EvidenceCheck.IsFabricated(Input, Good with { Player = player, Metrics = [metric], Rounds = [round] }));
	}

	[Theory]
	[InlineData("3 z 4, czyli 75%, runda 2, 17. sekunda", new string[0])]
	[InlineData("Przegrany clutch 1v3, 25% ze wsparciem", new string[0])]
	[InlineData("5 z 9 śmierci, 56%", new[] { "5", "9", "56" })]
	[InlineData("Ćwicz 10 minut", new[] { "10" })]
	public void Numbers_not_backed_by_the_cited_data_are_listed(string text, string[] expected)
	{
		Assert.Equal(expected, EvidenceCheck.NumbersToCheck(Input, Good with { Text = text }));
	}

	[Fact]
	public async Task A_run_is_resumed_without_paying_again_and_touches_only_its_set()
	{
		var workspace = CreateWorkspace(4);
		var api = new FakeApi();

		Assert.True(await Run(workspace, api, 1m));
		Assert.True(await Run(workspace, api, 1m));

		Assert.Equal(2, api.Calls);
		Assert.Equal(["match-001", "match-002"], workspace.Rows(EvalOptions.Dev).Select(r => r.Match));
		Assert.Empty(workspace.Rows(EvalOptions.Holdout));
		// 10 000 tokens in at 0.10 and 2 000 out at 0.50 USD per million.
		Assert.All(workspace.Rows(EvalOptions.Dev), r => Assert.Equal(0.002m, r.CostUsd));
	}

	[Fact]
	public async Task The_remaining_budget_is_passed_as_the_limit_of_the_next_request()
	{
		var api = new FakeApi();

		await Run(CreateWorkspace(4), api, 0.05m);

		Assert.Equal([0.05m, 0.048m], api.Limits);
	}

	[Fact]
	public async Task A_request_without_a_response_stops_the_run_and_is_retried_next_time()
	{
		var workspace = CreateWorkspace(4);

		Assert.False(await Run(workspace, new FakeApi { Fails = true }, 1m));
		var failed = Assert.Single(workspace.Rows(EvalOptions.Dev));
		Assert.False(failed.CostKnown);
		Assert.True(failed.CostUsd > 0);

		var api = new FakeApi();
		Assert.True(await Run(workspace, api, 1m));
		Assert.Equal(2, api.Calls);
	}

	[Fact]
	public void Scores_count_accurate_fabricated_and_missed_findings()
	{
		var invented = Good with { Metrics = ["Kast:CT"] };
		var second = Good with { Text = "Drugi wniosek." };
		TestSetMatchDto[] matches = [Match(1)];
		EvalRow[] rows = [Row("match-001", "a", Good, second, invented)];
		var review = EvalScorer.BuildReview(matches, rows, null);
		Assert.Equal(2, review.Matches[0].Findings.Count);

		var open = Assert.Single(EvalScorer.Score(matches, rows, review));
		Assert.Null(open.Missed);

		var filled = Fill(review, i => i.Text == Good.Text ? i with { Verdict = "accurate", Covers = ["N1"] } : i with { Verdict = "fabricated", Covers = ["N2"] });
		var score = Assert.Single(EvalScorer.Score(matches, rows, filled));

		Assert.Equal((2, 2, 1, 1, 1), (score.Findings, score.Judged, score.Accurate, score.FabricatedEvidence, score.FabricatedByReview));
		// N2 is claimed only by a fabricated finding, so it still counts as missed.
		Assert.Equal((1, 2), (score.Missed, score.CoachNotes));
	}

	[Fact]
	public void Configurations_are_compared_only_on_matches_both_answered()
	{
		var scores = EvalScorer.Score([Match(1), Match(2)], [Row("match-001", "a", Good), Row("match-002", "a", Good), Row("match-002", "b")], null);

		Assert.All(scores, s => Assert.Equal(1, s.Matches));
	}

	[Fact]
	public void Refreshing_the_worksheet_keeps_verdicts_and_hides_the_model()
	{
		TestSetMatchDto[] matches = [Match(1)];
		var first = Fill(EvalScorer.BuildReview(matches, [Row("match-001", Model, Good)], null), i => i with { Verdict = "accurate" });

		var second = EvalScorer.BuildReview(matches, [Row("match-001", Model, Good), Row("match-001", "b", Good with { Text = "Nowy." })], first);

		Assert.Equal(["accurate", null], second.Matches[0].Findings.OrderBy(f => f.Verdict is null).Select(f => f.Verdict));
		Assert.DoesNotContain("claude", System.Text.Json.JsonSerializer.Serialize(second));
	}

	[Theory]
	[InlineData("acurate", "N1")]
	[InlineData("accurate", "N7")]
	public void A_typo_in_the_worksheet_is_reported(string verdict, string note)
	{
		TestSetMatchDto[] matches = [Match(1)];
		EvalRow[] rows = [Row("match-001", "a", Good)];
		var review = Fill(EvalScorer.BuildReview(matches, rows, null), i => i with { Verdict = verdict, Covers = [note] });

		Assert.Throws<EvalInputException>(() => EvalScorer.Score(matches, rows, review));
	}

	[Theory]
	[InlineData("run|{0}|--model|claude-haiku-5-5")]
	[InlineData("run|{0}|--max-usd|1")]
	[InlineData("judge|{0}")]
	[InlineData("report|{0}|--set|all")]
	[InlineData("init|{0}|--export|missing.json")]
	[InlineData("delete|{0}")]
	public void Incomplete_or_unknown_arguments_are_refused(string line)
	{
		Assert.Throws<EvalInputException>(() => EvalOptions.Parse(string.Format(line, _root).Split('|')));
	}

	[Fact]
	public void A_work_folder_inside_a_repository_is_refused()
	{
		Directory.CreateDirectory(Path.Combine(_root, ".git"));

		Assert.Throws<EvalInputException>(() => EvalOptions.Parse(["report", Path.Combine(_root, "eval")]));
	}

	[Fact]
	public void Wilson_interval_matches_the_known_value()
	{
		var (low, high) = EvalReport.Wilson(8, 10);

		Assert.Equal((49.0, 94.3), (Math.Round(low, 1), Math.Round(high, 1)));
	}

	#endregion

	#region Private Methods

	private static TestSetMatchDto Match(int number) => new(
		$"match-{number:D3}", "Mirage", [], Input, [], [new TestSetFindingDto("rater-1", 1, "Uwaga A", 3), new TestSetFindingDto("rater-1", 1, "Uwaga B", null)]);

	private static EvalRow Row(string match, string config, params AiFindingDraft[] drafts) =>
		new(match, config, Model, true, drafts, 1, 1, 0.01m, true, DateTime.UnixEpoch);

	private static ReviewBook Fill(ReviewBook book, Func<ReviewItem, ReviewItem> fill) =>
		book with { Matches = book.Matches.Select(m => m with { Findings = m.Findings.Select(fill).ToList() }).ToList() };

	private EvalWorkspace CreateWorkspace(int matches)
	{
		var export = Path.Combine(_root, "in.json");
		File.WriteAllText(export, System.Text.Json.JsonSerializer.Serialize(
			new InsightTestSetDto(2, Enumerable.Range(1, matches).Select(i => Match(i)).ToList()), System.Text.Json.JsonSerializerOptions.Web));
		return EvalWorkspace.Create(Path.Combine(_root, "work"), export);
	}

	private static Task<bool> Run(EvalWorkspace workspace, FakeApi api, decimal maxUsd) =>
		new EvalRunner(workspace, settings =>
		{
			api.Limits.Add(settings.MaxCostUsdPerRequest);
			return api;
		}, TextWriter.Null).RunAsync(EvalOptions.Dev, Model, "medium", maxUsd, CancellationToken.None);

	#endregion

	#region Private Types

	private sealed class FakeApi : IInsightGenerator
	{
		public bool Fails { get; init; }

		public int Calls { get; private set; }

		public List<decimal> Limits { get; } = [];

		public bool IsConfigured => true;

		public string Version => "fake";

		public string OpponentSummaryVersion => "fake";

		public Task<OpponentSummaryResult> SummarizeOpponentAsync(AiOpponentInput input, CancellationToken cancellationToken) =>
			throw new NotSupportedException("The eval only asks about matches.");

		public Task<InsightGeneratorResult> GenerateAsync(AiMatchInput input, CancellationToken cancellationToken)
		{
			Calls++;
			return Task.FromResult(Fails
				? new InsightGeneratorResult(InsightGeneratorStatus.Failed, [])
				: new InsightGeneratorResult(InsightGeneratorStatus.Generated, [Good]) { Usage = new InsightUsage(Model, 10_000, 2_000) });
		}
	}

	#endregion
}
