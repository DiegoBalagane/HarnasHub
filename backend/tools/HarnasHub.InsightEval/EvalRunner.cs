#region Usings

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Ai;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Asks one model about every match of a set with the app's own prompt and generator, within a spending limit.</summary>
public class EvalRunner(EvalWorkspace workspace, Func<AiInsightSettings, IInsightGenerator> createGenerator, TextWriter output)
{
	#region Private Fields

	// Documented starting assumption, used until a model has measured results.
	private const long AssumedOutputPerPlayer = 3_000;

	private static readonly int MaxOutput = new AiInsightSettings().MaxOutputTokens;

	#endregion

	#region Public Methods

	/// <summary>Model, effort and prompt; the prompt's hash separates edits made without a version bump.</summary>
	public static string Config(string model, string effort)
	{
		var prompt = ClaudeInsightPrompt.System + string.Concat(ClaudeInsightPrompt.Schema.Select(p => p.Key + p.Value.GetRawText()));
		var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(prompt.ReplaceLineEndings("\n"))))[..6];
		return $"{model}/{effort}/v{ClaudeInsightPrompt.Version}-{hash}";
	}

	/// <summary>Prints the expected and highest possible price of one pass per model; sends nothing.</summary>
	public void Estimate(string set, string effort)
	{
		var rows = workspace.Rows(set).Concat(workspace.Rows(EvalOptions.Dev)).Where(r => r.CostKnown).ToList();
		foreach (var model in ModelPricing.Models)
		{
			var measured = rows.Where(r => r.Config.StartsWith($"{model}/{effort}/", StringComparison.Ordinal)).ToList();
			var pending = Pending(set, Config(model, effort));
			var expected = pending.Sum(m => ModelPricing.Cost(
				model,
				Characters(m.Input) / 3,
				measured.Count > 0
					? (long)measured.Average(r => r.OutputTokens)
					: Math.Min(MaxOutput, m.Input.Players.Count * AssumedOutputPerPlayer)));
			var highest = pending.Sum(m => WorstCase(model, m.Input));
			output.WriteLine($"{model}: {pending.Count} meczów, ok. {Usd(expected)} USD, najwyżej {Usd(highest)} USD"
				+ (measured.Count > 0 ? " (wyjście zmierzone)" : " (wyjście założone)"));
		}
	}

	/// <summary>PAID. Sends the matches this configuration has no answer for and stops before the limit could be passed.
	/// Returns false when it stopped early.</summary>
	public async Task<bool> RunAsync(string set, string model, string effort, decimal maxUsd, CancellationToken cancellationToken)
	{
		var config = Config(model, effort);
		var spent = 0m;
		foreach (var (match, input) in Pending(set, config))
		{
			var worstCase = WorstCase(model, input);
			var prices = ModelPricing.For(model, Characters(input) / 2);
			var generator = createGenerator(new AiInsightSettings
			{
				PaidRequestsEnabled = true, // "run" is started by hand and capped by --max-usd.
				Model = model,
				Effort = effort,
				MaxCostUsdPerRequest = maxUsd - spent,
				InputUsdPerMillionTokens = prices.Input,
				OutputUsdPerMillionTokens = prices.Output
			});

			var result = await generator.GenerateAsync(input, cancellationToken);
			if (result.Status == InsightGeneratorStatus.NotConfigured)
			{
				throw new EvalInputException("Brak zmiennej środowiskowej ANTHROPIC_API_KEY.");
			}

			if (result.Status == InsightGeneratorStatus.CostLimitExceeded)
			{
				output.WriteLine($"Stop przed {match}: kolejne zapytanie mogłoby przekroczyć limit {Usd(maxUsd)} USD. Wydano do {Usd(spent)} USD.");
				return false;
			}

			var usage = result.Usage;
			var cost = usage is null ? worstCase : ModelPricing.Cost(model, usage.InputTokens, usage.OutputTokens);
			spent += cost;
			workspace.Append(new EvalRow(
				match, config, usage?.Model, result.Status == InsightGeneratorStatus.Generated, result.Findings,
				usage?.InputTokens ?? 0, usage?.OutputTokens ?? 0, cost, usage is not null, DateTime.UtcNow));
			output.WriteLine($"{match}: {result.Status}, {result.Findings.Count} wniosków, {(usage is null ? "do " : "")}{Usd(cost)} USD");

			if (usage is null)
			{
				output.WriteLine("Stop: brak odpowiedzi API. Sprawdź błąd powyżej i uruchom ponownie.");
				return false;
			}

			if (!usage.Model.StartsWith(model, StringComparison.Ordinal))
			{
				throw new EvalInputException($"Odpowiedział inny model: {usage.Model} zamiast {model}.");
			}
		}

		output.WriteLine($"{config}: gotowe, wydano {Usd(spent)} USD.");
		return true;
	}

	#endregion

	#region Private Methods

	private List<(string Match, AiMatchInput Input)> Pending(string set, string config)
	{
		var done = workspace.Rows(set).Where(r => r.Config == config && r.CostKnown).Select(r => r.Match).ToHashSet();
		return workspace.Matches(set).Where(m => !done.Contains(m.Match)).Select(m => (m.Match, m.AiInput!)).ToList();
	}

	private static int Characters(AiMatchInput input) => ClaudeInsightPrompt.CharacterCount(ClaudeInsightPrompt.UserMessage(input));

	private static decimal WorstCase(string model, AiMatchInput input)
	{
		var characters = Characters(input);
		var (inputPrice, outputPrice) = ModelPricing.For(model, characters / 2);
		return ClaudeInsightPrompt.WorstCaseUsd(characters, MaxOutput, inputPrice, outputPrice);
	}

	private static string Usd(decimal value) => value.ToString("0.0000", CultureInfo.InvariantCulture);

	#endregion
}
