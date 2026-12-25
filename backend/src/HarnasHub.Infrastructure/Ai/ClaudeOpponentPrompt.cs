#region Usings

using System.Text.Json;
using HarnasHub.Application.Features.OpponentReport.Ai;

#endregion

namespace HarnasHub.Infrastructure.Ai;

/// <summary>System prompt, response schema and response parsing of the Claude opponent summary request.</summary>
internal static class ClaudeOpponentPrompt
{
	#region Internal Fields

	/// <summary>Bump on every change of the prompt or schema so stored summaries are regenerated.</summary>
	internal const int Version = 1;

	internal const string System = """
		You are a Counter-Strike 2 coach's assistant. The user message is JSON with numbers about one opponent team, taken from
		demos of their games. Write at most 5 points that help prepare against them. Fewer is better than weak ones; none is fine.

		Rules:
		- Use only the given data. Never invent numbers, positions, players, names or intentions.
		- "text": Polish, 1-2 sentences, at most 300 characters: what the opponent tends to do and how to answer it.
		- "metrics": ids copied exactly from the list. At least one.
		- A metric is count/sample. When its confidence is "Low", say it is a weak signal and avoid words like "zawsze".

		Metric ids are Map:Side:Name[:Variant] or Economy:Name:Buy; Side is the opponent's side. Target (site their T rounds
		went to), Timing (execute before 0:35 is Fast, after 1:15 Late), Grenade (T rounds with the same throw, type and area),
		PistolTarget, Setup (CT defence, e.g. 2A-1M-2B), Stack (CT rounds with three or more on a site), AwpArea (their AWP
		kills by area), EarlyKill (CT rounds with a kill before 0:25), Retake, Save (CT rounds after a plant), RetakeWon
		(retakes won), Economy:Buy (rounds won with that buy), Economy:AfterLostPistol (buy after a lost pistol round).
		""";

	internal static readonly IReadOnlyDictionary<string, JsonElement> Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""
		{
		  "type": "object",
		  "additionalProperties": false,
		  "required": ["points"],
		  "properties": {
		    "points": {
		      "type": "array",
		      "items": {
		        "type": "object",
		        "additionalProperties": false,
		        "required": ["text", "metrics"],
		        "properties": {
		          "text": { "type": "string" },
		          "metrics": { "type": "array", "items": { "type": "string" } }
		        }
		      }
		    }
		  }
		}
		""")!;

	#endregion

	#region Internal Methods

	internal static string UserMessage(AiOpponentInput input) => JsonSerializer.Serialize(input, JsonSerializerOptions.Web);

	/// <summary>Characters of the whole request: prompt, schema and message.</summary>
	internal static int CharacterCount(string message) =>
		System.Length + message.Length + Schema.Sum(p => p.Value.GetRawText().Length);

	/// <summary>Reads the points; null when the text isn't the expected JSON.</summary>
	internal static IReadOnlyList<AiOpponentPointDraft>? Parse(string json)
	{
		try
		{
			return JsonSerializer.Deserialize<Response>(json, JsonSerializerOptions.Web)?.Points?.Where(p => p is not null).ToList();
		}
		catch (JsonException)
		{
			return null;
		}
	}

	#endregion

	#region Private Types

	private sealed record Response(List<AiOpponentPointDraft>? Points);

	#endregion
}
