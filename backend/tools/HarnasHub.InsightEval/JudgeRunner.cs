#region Usings

using System.Globalization;
using HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;
using HarnasHub.Infrastructure.Ai;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Has the judge rate every finding that has no verdict yet, together with findings the coach already rated in the
/// app, so its agreement with the coach can be measured.</summary>
public class JudgeRunner(EvalWorkspace workspace, IJudgeClient judge, TextWriter output)
{
	#region Private Fields

	// Starting assumption: about 100 tokens per verdict plus thinking.
	private const long AssumedOutputPerBatch = 6_000;

	#endregion

	#region Public Methods

	/// <summary>Prints the expected and highest possible price of the missing verdicts; sends nothing.</summary>
	public void Estimate(string set)
	{
		var batches = Pending(set);
		var measured = workspace.JudgeRows(set).Where(r => r.CostKnown).Select(r => r.OutputTokens).ToList();
		var outputTokens = measured.Count > 0 ? (long)measured.Average() : AssumedOutputPerBatch;
		var expected = batches.Sum(b => ModelPricing.Cost(JudgePrompt.Model, JudgePrompt.CharacterCount(b.Message) / 3, outputTokens));
		output.WriteLine($"sędzia {JudgePrompt.Model}: {batches.Sum(b => b.Items.Count)} wniosków w {batches.Count} zapytaniach, "
			+ $"ok. {Usd(expected)} USD, najwyżej {Usd(batches.Sum(b => WorstCase(b.Message)))} USD (dla wniosków, które już są)");
	}

	/// <summary>PAID. Stops before the limit could be passed; returns false when it stopped early.</summary>
	public async Task<bool> RunAsync(string set, decimal maxUsd, CancellationToken cancellationToken)
	{
		var spent = 0m;
		var missing = 0;
		foreach (var batch in Pending(set))
		{
			var worstCase = WorstCase(batch.Message);
			if (spent + worstCase > maxUsd)
			{
				output.WriteLine($"Stop przed {batch.Match}: kolejne zapytanie mogłoby przekroczyć limit {Usd(maxUsd)} USD. Wydano do {Usd(spent)} USD.");
				return false;
			}

			var answer = await judge.AskAsync(batch.Message, cancellationToken);
			var usage = answer?.Usage;
			var cost = usage is null ? worstCase : ModelPricing.Cost(JudgePrompt.Model, usage.InputTokens, usage.OutputTokens);
			var verdicts = JudgePrompt.Parse(answer?.Json, batch.Notes, batch.Items);
			spent += cost;
			missing += batch.Items.Count - verdicts.Count;
			workspace.Append(new JudgeRow(
				batch.Match, JudgePrompt.Version, usage?.Model, verdicts, usage?.InputTokens ?? 0, usage?.OutputTokens ?? 0,
				cost, usage is not null, DateTime.UtcNow));
			output.WriteLine($"{batch.Match}: {verdicts.Count} z {batch.Items.Count} werdyktów, {(usage is null ? "do " : "")}{Usd(cost)} USD");

			if (usage is null)
			{
				return false;
			}

			if (!usage.Model.StartsWith(JudgePrompt.Model, StringComparison.Ordinal))
			{
				throw new EvalInputException($"Odpowiedział inny model: {usage.Model} zamiast {JudgePrompt.Model}.");
			}
		}

		output.WriteLine($"Sędzia: wydano {Usd(spent)} USD, bez werdyktu: {missing}{(missing > 0 ? " (uruchom ponownie)" : "")}.");
		return missing == 0;
	}

	#endregion

	#region Private Methods

	private List<Batch> Pending(string set)
	{
		var matches = workspace.Matches(set);
		var done = EvalScorer.JudgeLabels(workspace.JudgeRows(set));
		var book = EvalScorer.BuildReview(matches, workspace.Rows(set), null);
		return matches.Zip(book.Matches).SelectMany(pair => pair.Second.Findings
				.Concat(EvalScorer.CoachRated(pair.First).Select(r => r.Item))
				.Where(i => !done.ContainsKey(i.Id)).DistinctBy(i => i.Id).OrderBy(i => i.Id, StringComparer.Ordinal)
				.Chunk(JudgePrompt.BatchSize)
				.Select(items => new Batch(pair.First, pair.Second.CoachNotes, items)))
			.ToList();
	}

	private static decimal WorstCase(string message)
	{
		var characters = JudgePrompt.CharacterCount(message);
		var (input, outputPrice) = ModelPricing.For(JudgePrompt.Model, characters / 2);
		return ClaudeInsightPrompt.WorstCaseUsd(characters, JudgePrompt.MaxOutputTokens, input, outputPrice);
	}

	private static string Usd(decimal value) => value.ToString("0.0000", CultureInfo.InvariantCulture);

	#endregion

	#region Private Types

	private sealed class Batch(TestSetMatchDto match, IReadOnlyList<ReviewNote> notes, IReadOnlyList<ReviewItem> items)
	{
		public string Match { get; } = match.Match;

		public IReadOnlyList<ReviewNote> Notes { get; } = notes;

		public IReadOnlyList<ReviewItem> Items { get; } = items;

		public string Message { get; } = JudgePrompt.UserMessage(match.AiInput!, notes, items);
	}

	#endregion
}
