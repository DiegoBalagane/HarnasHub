#region Usings

using System.Text.Json;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

#endregion

namespace HarnasHub.Infrastructure.Ai;

/// <summary>System prompt, response schema and response parsing of the Claude insight request.</summary>
internal static class ClaudeInsightPrompt
{
	#region Internal Fields

	/// <summary>Bump on every change of the prompt or schema so stored reports are regenerated.</summary>
	internal const int Version = 1;

	internal const string System = """
		You are a Counter-Strike 2 coach's assistant. The user message is JSON describing one match: for each of our players
		(pseudonyms P1, P2, ...) computed metrics and per-round facts. Write findings for each player: at most 3 of type
		"improve" and at most 3 of type "keep". Fewer is better than weak ones; none is fine.

		Rules:
		- Use only the given data. Never invent numbers, rounds, positions or intentions.
		- "text": Polish, 1-2 sentences, addressed to the player in the second person, with the numbers and one concrete
		  exercise for "improve". Never write a pseudonym in it. Avoid gendered verb forms.
		- "metrics": ids copied exactly from that player's "metrics" list. At least one.
		- "rounds": numbers of that player's rounds that show the point. At least one.
		- This is a single match. When a metric's sample is below minimumSample, describe what happened in this match and do
		  not call it a habit or use words like "zawsze" or "nawyk"; set confidence to "low".

		A metric is numerator/sample. Names: OpeningSuccess (won first duels / first duels), OpeningInvolvement (rounds with
		the first duel / rounds), TradedDeaths (deaths traded within 5 s / deaths), TradeOpportunitiesUsed (trades / teammate
		deaths nearby), IsolatedDeaths (deaths with no teammate nearby / deaths, lower is better), Kast (rounds with kill,
		assist, survival or trade / rounds), EarlyDeaths (deaths in the first 30 s / rounds, lower is better),
		DeathsAfterAdvantage (deaths right after gaining a man advantage, lower is better), Clutches (won / attempted),
		PostPlant and Retake (rounds won / rounds alive at the plant), RepeatedDeathZone (deaths in the most frequent zone /
		deaths, lower is better), EnemiesPerFlash, FlashToKill, TeamBlindsPerFlash (lower is better), LibraryGrenades
		(throws matching the team library / throws), FullBuyDifferential and AwpDifferential (kills minus deaths / rounds),
		Adr (damage / rounds), UnusedGrenadeValue (dollars of grenades held at death / deaths, lower is better).
		""";

	internal static readonly IReadOnlyDictionary<string, JsonElement> Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""
		{
		  "type": "object",
		  "additionalProperties": false,
		  "required": ["findings"],
		  "properties": {
		    "findings": {
		      "type": "array",
		      "items": {
		        "type": "object",
		        "additionalProperties": false,
		        "required": ["player", "type", "text", "metrics", "rounds", "confidence"],
		        "properties": {
		          "player": { "type": "string" },
		          "type": { "type": "string", "enum": ["improve", "keep"] },
		          "text": { "type": "string" },
		          "metrics": { "type": "array", "items": { "type": "string" } },
		          "rounds": { "type": "array", "items": { "type": "integer" } },
		          "confidence": { "type": "string", "enum": ["low", "medium", "high"] }
		        }
		      }
		    }
		  }
		}
		""")!;

	#endregion

	#region Internal Methods

	internal static string UserMessage(AiMatchInput input) => JsonSerializer.Serialize(input, JsonSerializerOptions.Web);

	/// <summary>Characters of the whole request: prompt, schema and message.</summary>
	internal static int CharacterCount(string message) =>
		System.Length + message.Length + Schema.Sum(p => p.Value.GetRawText().Length);

	/// <summary>Reads the findings; null when the text isn't the expected JSON.</summary>
	internal static IReadOnlyList<AiFindingDraft>? Parse(string json)
	{
		try
		{
			return JsonSerializer.Deserialize<Response>(json, JsonSerializerOptions.Web)?.Findings?.Where(f => f is not null).ToList();
		}
		catch (JsonException)
		{
			return null;
		}
	}

	/// <summary>Worst-case price of a request: two characters per input token and the whole output limit used.</summary>
	internal static decimal WorstCaseUsd(int inputCharacters, int maxOutputTokens, decimal inputPrice, decimal outputPrice) =>
		(inputCharacters / 2m * inputPrice + maxOutputTokens * outputPrice) / 1_000_000m;

	#endregion

	#region Private Types

	private sealed record Response(List<AiFindingDraft>? Findings);

	#endregion
}
