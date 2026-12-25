namespace HarnasHub.Core.Options;

/// <summary>Model and cost settings of the model-written match findings. The API key is deliberately not here: it is read
/// only from the <c>ANTHROPIC_API_KEY</c> environment variable.</summary>
public class AiInsightSettings
{
	public const string SectionName = "AiInsights";

	/// <summary>Allows billed requests to the external model. Off by default: a key alone never sends or pays for anything.</summary>
	public bool PaidRequestsEnabled { get; set; }

	/// <summary>Claude model ID.</summary>
	public string Model { get; set; } = "claude-opus-5-6";

	/// <summary>Effort level: low, medium, high, xhigh or max.</summary>
	public string Effort { get; set; } = "medium";

	/// <summary>Output limit of one request, thinking included.</summary>
	public int MaxOutputTokens { get; set; } = 16000;

	/// <summary>A request whose worst case would cost more is not sent.</summary>
	public decimal MaxCostUsdPerRequest { get; set; } = 0.60m;

	/// <summary>Price of the model per million input tokens; change together with <see cref="Model"/>.</summary>
	public decimal InputUsdPerMillionTokens { get; set; } = 4m;

	/// <summary>Price of the model per million output tokens; change together with <see cref="Model"/>.</summary>
	public decimal OutputUsdPerMillionTokens { get; set; } = 20m;

	/// <summary>Time limit of one request.</summary>
	public int TimeoutSeconds { get; set; } = 300;
}
