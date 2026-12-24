#region Usings

using System.Security.Cryptography;
using System.Text.Json;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Builds the coach's blind worksheet and turns the filled one into scores.</summary>
public static class EvalScorer
{
	#region Private Fields

	private const string AccurateVerdict = "accurate";
	private const string FabricatedVerdict = "fabricated";

	private const string Instructions =
		"Przy każdym wniosku wpisz verdict: accurate (trafny), inaccurate (nietrafny), irrelevant (nieistotny) albo fabricated "
		+ "(zmyślony, bez pokrycia w danych). W covers wpisz id uwag trenera, które ten wniosek oddaje, np. [\"N1\"]. "
		+ "numbersToCheck to liczby spoza przytoczonych danych; mogą być poprawne, np. czas ćwiczenia.";

	#endregion

	#region Public Fields

	/// <summary>Allowed verdicts.</summary>
	public static readonly IReadOnlySet<string> Verdicts = new HashSet<string> { AccurateVerdict, "inaccurate", "irrelevant", FabricatedVerdict };

	#endregion

	#region Public Methods

	/// <summary>Worksheet with every accepted finding, ordered by hash so the model can't be guessed; verdicts already
	/// given in <paramref name="existing"/> are kept.</summary>
	public static ReviewBook BuildReview(IReadOnlyList<TestSetMatchDto> matches, IReadOnlyList<EvalRow> rows, ReviewBook? existing)
	{
		var filled = Items(existing);
		return new ReviewBook(Instructions, matches.Select(match =>
		{
			var input = match.AiInput!;
			var added = rows.Where(r => r.Match == match.Match).SelectMany(r => Accepted(input, r)).Select(d => ToItem(match.Match, input, d));
			var kept = existing?.Matches.FirstOrDefault(m => m.Match == match.Match)?.Findings ?? [];
			var notes = match.Missed.Select((n, i) => new ReviewNote($"N{i + 1}", n.Text, n.Importance)).ToList();
			return new ReviewMatch(match.Match, match.Map, notes, kept.Concat(added).DistinctBy(i => i.Id)
				.Select(i => filled.GetValueOrDefault(i.Id, i)).OrderBy(i => i.Id, StringComparer.Ordinal).ToList());
		}).ToList());
	}

	/// <summary>Verdicts of the current judge version by finding id.</summary>
	public static IReadOnlyDictionary<string, JudgeVerdict> JudgeLabels(IEnumerable<JudgeRow> rows) =>
		rows.Where(r => r.Judge == JudgePrompt.Version).SelectMany(r => r.Verdicts).DistinctBy(v => v.Id).ToDictionary(v => v.Id);

	/// <summary>Model findings the coach rated in the app; a finding on which raters disagree is left out.</summary>
	public static IReadOnlyList<(ReviewItem Item, bool Accurate)> CoachRated(TestSetMatchDto match) => match.Ratings
		.Where(r => r.Player is not null && !string.IsNullOrWhiteSpace(r.Detail))
		.GroupBy(r => (Player: r.Player!, Type: r.Tone == nameof(InsightTone.Negative) ? "improve" : "keep", Text: r.Detail!))
		.Where(g => g.Select(r => r.Verdict == InsightVerdict.Accurate).Distinct().Count() == 1)
		.Select(g => (
			new ReviewItem(Hash(new { match.Match, g.Key.Player, g.Key.Type, g.Key.Text }), g.Key.Player, g.Key.Type, g.Key.Text, [], [], [], null, []),
			g.First().Verdict == InsightVerdict.Accurate))
		.ToList();

	/// <summary>Compares the judge with the coach's ratings from the app and with verdicts from the worksheet.</summary>
	public static JudgeAgreement Agreement(
		IReadOnlyList<TestSetMatchDto> matches, ReviewBook? review, IReadOnlyDictionary<string, JudgeVerdict> judge)
	{
		var pairs = matches.SelectMany(CoachRated).Select(r => (r.Item.Id, r.Accurate))
			.Concat(Items(review).Values.Where(i => i.Verdict is not null).Select(i => (i.Id, Accurate: i.Verdict == AccurateVerdict)))
			.Where(p => judge.ContainsKey(p.Id))
			.Select(p => (Coach: p.Accurate, Judge: judge[p.Id].Verdict == AccurateVerdict)).ToList();
		return new JudgeAgreement(
			pairs.Count, pairs.Count(p => p.Coach == p.Judge), pairs.Count(p => p.Judge && !p.Coach), pairs.Count(p => p.Coach && !p.Judge));
	}

	/// <summary>Scores every configuration on the matches all of them answered, so the comparison is like for like.
	/// The coach's verdict wins over the judge's.</summary>
	public static IReadOnlyList<EvalScore> Score(
		IReadOnlyList<TestSetMatchDto> matches, IReadOnlyList<EvalRow> rows, ReviewBook? review,
		IReadOnlyDictionary<string, JudgeVerdict>? judge = null)
	{
		var items = Items(review);
		Check(matches, items.Values, review);
		var labels = (judge ?? new Dictionary<string, JudgeVerdict>()).ToDictionary(p => p.Key, p => new Label(p.Value.Verdict, p.Value.Covers, false));
		foreach (var item in items.Values.Where(i => i.Verdict is not null))
		{
			labels[item.Id] = new Label(item.Verdict!, item.Covers, true);
		}

		var configs = rows.Where(r => r.CostKnown).GroupBy(r => r.Config).ToList();
		var common = matches.Where(m => configs.All(c => c.Any(r => r.Match == m.Match))).ToList();
		return configs.Select(c => ScoreOne(c.Key, common, c.ToList(), labels)).OrderBy(s => s.Config, StringComparer.Ordinal).ToList();
	}

	#endregion

	#region Private Methods

	private static EvalScore ScoreOne(
		string config, List<TestSetMatchDto> matches, List<EvalRow> rows, Dictionary<string, Label> labels)
	{
		int failures = 0, findings = 0, accurate = 0, evidence = 0, byReview = 0, coach = 0, numbers = 0, judged = 0, missed = 0, notes = 0;
		var cost = 0m;
		foreach (var match in matches)
		{
			var row = rows.First(r => r.Match == match.Match);
			var items = Accepted(match.AiInput!, row).Select(d => ToItem(match.Match, match.AiInput!, d)).ToList();
			var verdicts = items.Select(i => labels.GetValueOrDefault(i.Id)).OfType<Label>().ToList();

			failures += row.Generated ? 0 : 1;
			findings += items.Count;
			judged += verdicts.Count;
			coach += verdicts.Count(v => v.ByCoach);
			accurate += verdicts.Count(v => v.Verdict == AccurateVerdict);
			byReview += verdicts.Count(v => v.Verdict == FabricatedVerdict);
			evidence += row.Drafts.Count(d => EvidenceCheck.IsFabricated(match.AiInput!, d));
			numbers += items.Count(i => i.NumbersToCheck.Count > 0);
			notes += match.Missed.Count;
			// Only an accurate finding counts as saying what the coach said.
			var covered = verdicts.Where(v => v.Verdict == AccurateVerdict).SelectMany(v => v.Covers).Distinct().Count();
			missed += match.Missed.Count - covered;
			cost += row.CostUsd;
		}

		return new EvalScore(
			config, matches.Count, failures, findings, judged, coach, accurate, evidence, byReview, numbers,
			judged == findings ? missed : null, notes, matches.Count == 0 ? 0 : cost / matches.Count);
	}

	private static IReadOnlyList<AiFindingDraft> Accepted(AiMatchInput input, EvalRow row) =>
		AiFindingValidator.Validate(input, row.Drafts).Accepted;

	private static ReviewItem ToItem(string match, AiMatchInput input, AiFindingDraft draft)
	{
		var player = input.Players.First(p => p.Player == draft.Player);
		return new ReviewItem(
			Hash(new { match, draft.Player, draft.Type, draft.Text, draft.Metrics, draft.Rounds }),
			draft.Player, draft.Type, draft.Text,
			draft.Metrics.Select(id => player.Metrics.First(m => m.Id == id))
				.Select(m => $"{m.Id} = {m.Numerator}/{m.Sample} (minimum {m.MinimumSample})").ToList(),
			draft.Rounds, EvidenceCheck.NumbersToCheck(input, draft), null, []);
	}

	private static string Hash(object identity) =>
		Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(identity)))[..12];

	private static Dictionary<string, ReviewItem> Items(ReviewBook? book) =>
		book?.Matches.SelectMany(m => m.Findings).ToDictionary(i => i.Id) ?? [];

	// A typo in the hand-filled file must not silently change a score.
	private static void Check(IReadOnlyList<TestSetMatchDto> matches, IEnumerable<ReviewItem> items, ReviewBook? review)
	{
		var badVerdict = items.FirstOrDefault(i => i.Verdict is not null && !Verdicts.Contains(i.Verdict));
		if (badVerdict is not null)
		{
			throw new EvalInputException($"Nieznany verdict \"{badVerdict.Verdict}\" przy wniosku {badVerdict.Id}.");
		}

		foreach (var match in review?.Matches ?? [])
		{
			var count = matches.FirstOrDefault(m => m.Match == match.Match)?.Missed.Count ?? 0;
			var known = Enumerable.Range(1, count).Select(i => $"N{i}").ToHashSet();
			var bad = match.Findings.FirstOrDefault(f => f.Covers is null || f.Covers.Any(c => !known.Contains(c)));
			if (bad is not null)
			{
				throw new EvalInputException($"Nieznana uwaga w covers przy wniosku {bad.Id} ({match.Match}).");
			}
		}
	}

	#endregion

	#region Private Types

	private sealed record Label(string Verdict, IReadOnlyList<string> Covers, bool ByCoach);

	#endregion
}
