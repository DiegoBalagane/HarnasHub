#region Usings

using Anthropic;
using Anthropic.Models.Messages;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Ai;

/// <summary><see cref="IInsightGenerator"/> backed by the Claude Messages API with structured JSON output.</summary>
public class ClaudeInsightGenerator(IOptions<AiInsightSettings> options, ILogger<ClaudeInsightGenerator> logger) : IInsightGenerator
{
	#region Private Fields

	private const string ApiKeyVariable = "ANTHROPIC_API_KEY";

	private readonly AiInsightSettings _settings = options.Value;
	private readonly string? _apiKey = Environment.GetEnvironmentVariable(ApiKeyVariable);

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

	/// <inheritdoc />
	public string Version => $"{_settings.Model}/{_settings.Effort}/v{ClaudeInsightPrompt.Version}";

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<InsightGeneratorResult> GenerateAsync(AiMatchInput input, CancellationToken cancellationToken)
	{
		if (!IsConfigured)
		{
			return Result(InsightGeneratorStatus.NotConfigured);
		}

		var message = ClaudeInsightPrompt.UserMessage(input);
		var characters = ClaudeInsightPrompt.CharacterCount(message);
		var worstCase = ClaudeInsightPrompt.WorstCaseUsd(
			characters, _settings.MaxOutputTokens, _settings.InputUsdPerMillionTokens, _settings.OutputUsdPerMillionTokens);
		if (worstCase > _settings.MaxCostUsdPerRequest)
		{
			logger.LogWarning("Pominięto wnioski AI: koszt do {WorstCase} USD przekracza limit {Limit} USD",
				worstCase, _settings.MaxCostUsdPerRequest);
			return Result(InsightGeneratorStatus.CostLimitExceeded);
		}

		try
		{
			// No retries: a request retried after a timeout can be billed twice, past the limit above.
			var client = new AnthropicClient { ApiKey = _apiKey, MaxRetries = 0, Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds) };
			var response = await client.Messages.Create(new MessageCreateParams
			{
				Model = _settings.Model,
				MaxTokens = _settings.MaxOutputTokens,
				System = ClaudeInsightPrompt.System,
				Messages = [new UserMessageParam { Content = message }],
				OutputConfig = new OutputConfig
				{
					Effort = Enum.Parse<Effort>(_settings.Effort, ignoreCase: true),
					Format = new JsonOutputFormat { Schema = ClaudeInsightPrompt.Schema }
				}
			}, cancellationToken);

			logger.LogInformation("Wnioski AI: {InputTokens} tokenów wejścia, {OutputTokens} wyjścia, stop {StopReason}",
				response.Usage.InputTokens, response.Usage.OutputTokens, response.StopReason?.Raw());

			var usage = new InsightUsage(response.Model.Raw(), response.Usage.InputTokens, response.Usage.OutputTokens);

			// Anything else (refusal, max_tokens, schema failure) may not match the schema.
			if (response.StopReason != "end_turn")
			{
				return Result(InsightGeneratorStatus.Failed) with { Usage = usage };
			}

			var json = response.Content.Select(block => block.Value).OfType<TextBlock>().LastOrDefault()?.Text;
			var findings = json is null ? null : ClaudeInsightPrompt.Parse(json);

			return new InsightGeneratorResult(
				findings is null ? InsightGeneratorStatus.Failed : InsightGeneratorStatus.Generated, findings ?? [])
			{ Usage = usage };
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			logger.LogWarning(ex, "Nie udało się wygenerować wniosków AI");
			return Result(InsightGeneratorStatus.Failed);
		}
	}

	#endregion

	#region Private Methods

	private static InsightGeneratorResult Result(InsightGeneratorStatus status) => new(status, []);

	#endregion
}
