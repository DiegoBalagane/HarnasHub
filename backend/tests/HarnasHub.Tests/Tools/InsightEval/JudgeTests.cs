#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Enums;
using HarnasHub.InsightEval;
using Xunit;

#endregion

namespace HarnasHub.Tests.Tools.InsightEval;

public sealed class JudgeTests : IDisposable
{
	#region Private Fields

	private static readonly AiMatchInput Input = new("Mirage",
	[
		new AiPlayerInput("P1", [new AiMetricInput("Kast:T", 3, 4, 100)],
			[new AiRoundFact(1, "T", true, "Full", 1, 0, true, false, false, null, null, false, false)])
	]);

	private readonly string _root = Directory.CreateTempSubdirectory("insight-judge-").FullName;
	private readonly EvalWorkspace _workspace;

	#endregion

	#region Public Constructors

	public JudgeTests()
	{
		var export = Path.Combine(_root, "in.json");
		var matches = new[] { Match("match-001"), Match("match-002") };
		File.WriteAllText(export, JsonSerializer.Serialize(new InsightTestSetDto(2, matches), JsonSerializerOptions.Web));
		_workspace = EvalWorkspace.Create(Path.Combine(_root, "work"), export);
		_workspace.Append(new EvalRow("match-001", "claude-haiku-5-5/x", "claude-haiku-5-5", true,
			[new AiFindingDraft("P1", "keep", "Nowy wniosek.", ["Kast:T"], [1], "low")], 1, 1, 0.01m, true, DateTime.UnixEpoch));
	}

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public void Dispose() => Directory.Delete(_root, recursive: true);

	[Fact]
	public async Task The_judge_is_not_told_the_author_or_the_coachs_rating()
	{
		var judge = new FakeJudge();

		await Run(judge, 1m);

		var message = Assert.Single(judge.Messages);
		Assert.Contains("Uwaga A", message);
		Assert.Contains("Oceniony trafnie.", message);
		Assert.DoesNotContain("claude", message);
		Assert.DoesNotContain("Accurate", message);
		Assert.DoesNotContain("tajny komentarz", message);
	}

	[Fact]
	public async Task Verdicts_score_the_run_and_measure_agreement_without_being_paid_twice()
	{
		var judge = new FakeJudge();

		Assert.True(await Run(judge, 1m));
		Assert.True(await Run(judge, 1m));

		Assert.Single(judge.Messages);
		var matches = _workspace.Matches(EvalOptions.Dev);
		var labels = EvalScorer.JudgeLabels(_workspace.JudgeRows(EvalOptions.Dev));
		var score = Assert.Single(EvalScorer.Score(matches, _workspace.Rows(EvalOptions.Dev), null, labels));
		Assert.Equal((1, 1, 0, 1, 0), (score.Findings, score.Judged, score.JudgedByCoach, score.Accurate, score.Missed));
		// The fake calls everything accurate; the coach rejected one of the two.
		Assert.Equal(new JudgeAgreement(2, 1, 1, 0), EvalScorer.Agreement(matches, null, labels));
	}

	[Fact]
	public async Task The_coachs_verdict_wins_over_the_judges()
	{
		await Run(new FakeJudge(), 1m);
		var matches = _workspace.Matches(EvalOptions.Dev);
		var rows = _workspace.Rows(EvalOptions.Dev);
		var book = EvalScorer.BuildReview(matches, rows, null);
		var filled = book with
		{
			Matches = book.Matches.Select(m => m with { Findings = m.Findings.Select(f => f with { Verdict = "fabricated" }).ToList() }).ToList()
		};

		var score = Assert.Single(EvalScorer.Score(matches, rows, filled, EvalScorer.JudgeLabels(_workspace.JudgeRows(EvalOptions.Dev))));

		Assert.Equal((1, 0, 1, 1), (score.JudgedByCoach, score.Accurate, score.FabricatedByReview, score.Missed));
	}

	[Fact]
	public async Task Nothing_is_sent_when_the_worst_case_passes_the_limit()
	{
		var judge = new FakeJudge();

		Assert.False(await Run(judge, 0.01m));

		Assert.Empty(judge.Messages);
	}

	[Fact]
	public async Task Findings_without_a_usable_verdict_are_asked_again()
	{
		Assert.False(await Run(new FakeJudge { Json = "{}" }, 1m));

		var judge = new FakeJudge();
		Assert.True(await Run(judge, 1m));
		Assert.Single(judge.Messages);
	}

	[Theory]
	[InlineData("""{"verdicts":[{"id":"a","verdict":"accurate","covers":["N1"],"reason":"x"}]}""", 1)]
	[InlineData("""{"verdicts":[{"id":"zzz","verdict":"accurate","covers":[],"reason":"x"}]}""", 0)]
	[InlineData("""{"verdicts":[{"id":"a","verdict":"great","covers":[],"reason":"x"}]}""", 0)]
	[InlineData("""{"verdicts":[{"id":"a","verdict":"accurate","covers":["N9"],"reason":"x"}]}""", 0)]
	[InlineData("""{"verdicts":[{"id":"a","verdict":"accurate","covers":[]},{"id":"a","verdict":"fabricated","covers":[]}]}""", 0)]
	[InlineData("not json", 0)]
	[InlineData(null, 0)]
	public void Only_verdicts_about_the_batch_are_accepted(string? json, int expected)
	{
		var verdicts = JudgePrompt.Parse(json, [new ReviewNote("N1", "x", null)], [new ReviewItem("a", "P1", "keep", "x", [], [], [], null, [])]);

		Assert.Equal(expected, verdicts.Count);
	}

	[Fact]
	public void The_judge_is_not_one_of_the_compared_models()
	{
		Assert.DoesNotContain(JudgePrompt.Model, ModelPricing.Models);
	}

	#endregion

	#region Private Methods

	private static TestSetMatchDto Match(string name) => new(name, "Mirage", [], Input,
		[Rating("Oceniony trafnie.", InsightVerdict.Accurate), Rating("Oceniony nietrafnie.", InsightVerdict.Inaccurate)],
		[new TestSetFindingDto("rater-1", 1, "Uwaga A", 3)]);

	private static TestSetRatingDto Rating(string text, InsightVerdict verdict) =>
		new("rater-1", "ai-finding", "P1", 0, "Positive", "AI", text, 4, verdict, null, "tajny komentarz");

	private Task<bool> Run(FakeJudge judge, decimal maxUsd) =>
		new JudgeRunner(_workspace, judge, TextWriter.Null).RunAsync(EvalOptions.Dev, maxUsd, CancellationToken.None);

	#endregion

	#region Private Types

	private sealed class FakeJudge : IJudgeClient
	{
		public string? Json { get; init; }

		public List<string> Messages { get; } = [];

		public Task<JudgeAnswer?> AskAsync(string message, CancellationToken cancellationToken)
		{
			Messages.Add(message);
			using var request = JsonDocument.Parse(message);
			var verdicts = request.RootElement.GetProperty("findings").EnumerateArray()
				.Select(f => new { id = f.GetProperty("id").GetString(), verdict = "accurate", covers = new[] { "N1" }, reason = "ok" });
			return Task.FromResult<JudgeAnswer?>(new JudgeAnswer(
				Json ?? JsonSerializer.Serialize(new { verdicts }), new InsightUsage(JudgePrompt.Model, 1_000, 500)));
		}
	}

	#endregion
}
