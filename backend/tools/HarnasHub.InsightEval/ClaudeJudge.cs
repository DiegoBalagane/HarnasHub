#region Usings

using Anthropic;
using Anthropic.Models.Messages;
using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Sends one judge request.</summary>
public interface IJudgeClient
{
	/// <summary>The answer, or null when no response came back.</summary>
	Task<JudgeAnswer?> AskAsync(string message, CancellationToken cancellationToken);
}

/// <summary>Response text, null when the model didn't finish normally, and what was billed.</summary>
public record JudgeAnswer(string? Json, InsightUsage Usage);

/// <summary><see cref="IJudgeClient"/> backed by the Claude Messages API.</summary>
public class ClaudeJudge(TextWriter errors) : IJudgeClient
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<JudgeAnswer?> AskAsync(string message, CancellationToken cancellationToken)
	{
		var key = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
		if (string.IsNullOrWhiteSpace(key))
		{
			throw new EvalInputException("Brak zmiennej środowiskowej ANTHROPIC_API_KEY.");
		}

		try
		{
			// No retries: a request retried after a timeout can be billed twice, past the spending limit.
			var client = new AnthropicClient { ApiKey = key, MaxRetries = 0, Timeout = TimeSpan.FromMinutes(5) };
			var response = await client.Messages.Create(new MessageCreateParams
			{
				Model = JudgePrompt.Model,
				MaxTokens = JudgePrompt.MaxOutputTokens,
				System = JudgePrompt.System,
				Messages = [new UserMessageParam { Content = message }],
				OutputConfig = new OutputConfig
				{
					Effort = Enum.Parse<Effort>(JudgePrompt.Effort, ignoreCase: true),
					Format = new JsonOutputFormat { Schema = JudgePrompt.Schema }
				}
			}, cancellationToken);

			var text = response.StopReason == "end_turn"
				? response.Content.Select(block => block.Value).OfType<TextBlock>().LastOrDefault()?.Text
				: null;
			return new JudgeAnswer(text, new InsightUsage(response.Model.Raw(), response.Usage.InputTokens, response.Usage.OutputTokens));
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			errors.WriteLine($"Sędzia nie odpowiedział: {ex.Message}");
			return null;
		}
	}

	#endregion
}
