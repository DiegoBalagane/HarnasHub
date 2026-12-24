namespace HarnasHub.InsightEval;

/// <summary>First-party API prices in USD per million tokens, checked 2026-12-23.</summary>
public static class ModelPricing
{
	#region Private Fields

	private const long HaikuTierTokens = 100_000;

	#endregion

	#region Public Fields

	/// <summary>The compared models.</summary>
	public static readonly IReadOnlyList<string> Models = ["claude-haiku-5-5", "claude-sonnet-5-6", "claude-opus-5-6"];

	#endregion

	#region Public Methods

	/// <summary>Input and output price; Haiku costs more above 100 thousand input tokens.</summary>
	public static (decimal Input, decimal Output) For(string model, long inputTokens) => model switch
	{
		"claude-haiku-5-5" => inputTokens > HaikuTierTokens ? (0.50m, 2.50m) : (0.10m, 0.50m),
		"claude-sonnet-5-6" => (2m, 10m),
		"claude-opus-5-6" or "claude-opus-5-5" => (4m, 20m),
		_ => throw new EvalInputException($"Brak cennika modelu {model}. Dostępne: {string.Join(", ", Models)}")
	};

	/// <summary>Price of one request.</summary>
	public static decimal Cost(string model, long inputTokens, long outputTokens)
	{
		var (input, output) = For(model, inputTokens);
		return (inputTokens * input + outputTokens * output) / 1_000_000m;
	}

	#endregion
}
