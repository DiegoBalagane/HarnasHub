#region Usings

using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Application.Features.OpponentReport.Ai;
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
	public bool IsConfigured => _settings.PaidRequestsEnabled && !string.IsNullOrWhiteSpace(_apiKey);

	/// <inheritdoc />
	public string Version => $"{_settings.Model}/{_settings.Effort}/v{ClaudeInsightPrompt.Version}";

	/// <inheritdoc />
	public string OpponentSummaryVersion => $"{_settings.Model}/{_settings.Effort}/opponent-v{ClaudeOpponentPrompt.Version}";

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<InsightGeneratorResult> GenerateAsync(AiMatchInput input, CancellationToken cancellationToken)
	{
		var message = ClaudeInsightPrompt.UserMessage(input);
		var (status, json, usage) = await SendAsync(
			ClaudeInsightPrompt.System, ClaudeInsightPrompt.Schema, message, ClaudeInsightPrompt.CharacterCount(message), cancellationToken);
		var findings = json is null ? null : ClaudeInsightPrompt.Parse(json);

		return new InsightGeneratorResult(
			status == InsightGeneratorStatus.Generated && findings is null ? InsightGeneratorStatus.Failed : status, findings ?? [])
		{ Usage = usage };
	}

	/// <inheritdoc />
	public async Task<OpponentSummaryResult> SummarizeOpponentAsync(AiOpponentInput input, CancellationToken cancellationToken)
	{
		var message = ClaudeOpponentPrompt.UserMessage(input);
		var (status, json, usage) = await SendAsync(
			ClaudeOpponentPrompt.System, ClaudeOpponentPrompt.Schema, message, ClaudeOpponentPrompt.CharacterCount(message), cancellationToken);
		var points = json is null ? null : ClaudeOpponentPrompt.Parse(json);

		return new OpponentSummaryResult(
			status == InsightGeneratorStatus.Generated && points is null ? InsightGeneratorStatus.Failed : status, points ?? [])
		{ Usage = usage };
	}

	#endregion

	#region Private Methods

	/// <summary>One request within the cost limit; the text is set only when the model finished normally.</summary>
	private async Task<(InsightGeneratorStatus Status, string? Json, InsightUsage? Usage)> SendAsync(
		string system,
		IReadOnlyDictionary<string, JsonElement> schema,
		string message,
		int characters,
		CancellationToken cancellationToken)
	{
		if (!IsConfigured)
		{
			return (InsightGeneratorStatus.NotConfigured, null, null);
		}

		var worstCase = ClaudeInsightPrompt.WorstCaseUsd(
			characters, _settings.MaxOutputTokens, _settings.InputUsdPerMillionTokens, _settings.OutputUsdPerMillionTokens);
		if (worstCase > _settings.MaxCostUsdPerRequest)
		{
			logger.LogWarning("Pominięto wnioski AI: koszt do {WorstCase} USD przekracza limit {Limit} USD",
				worstCase, _settings.MaxCostUsdPerRequest);
			return (InsightGeneratorStatus.CostLimitExceeded, null, null);
		}

		try
		{
			// No retries: a request retried after a timeout can be billed twice, past the limit above.
			var client = new AnthropicClient { ApiKey = _apiKey, MaxRetries = 0, Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds) };
			var response = await client.Messages.Create(new MessageCreateParams
			{
				Model = _settings.Model,
				MaxTokens = _settings.MaxOutputTokens,
				System = system,
				Messages = [new UserMessageParam { Content = message }],
				OutputConfig = new OutputConfig
				{
					Effort = Enum.Parse<Effort>(_settings.Effort, ignoreCase: true),
					Format = new JsonOutputFormat { Schema = schema }
				}
			}, cancellationToken);

			logger.LogInformation("Wnioski AI: {InputTokens} tokenów wejścia, {OutputTokens} wyjścia, stop {StopReason}",
				response.Usage.InputTokens, response.Usage.OutputTokens, response.StopReason?.Raw());

			var usage = new InsightUsage(response.Model.Raw(), response.Usage.InputTokens, response.Usage.OutputTokens);

			// Anything else (refusal, max_tokens, schema failure) may not match the schema.
			if (response.StopReason != "end_turn")
			{
				return (InsightGeneratorStatus.Failed, null, usage);
			}

			var json = response.Content.Select(block => block.Value).OfType<TextBlock>().LastOrDefault()?.Text;

			return (json is null ? InsightGeneratorStatus.Failed : InsightGeneratorStatus.Generated, json, usage);
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			logger.LogWarning(ex, "Nie udało się wygenerować wniosków AI");
			return (InsightGeneratorStatus.Failed, null, null);
		}
	}

	#endregion
}
