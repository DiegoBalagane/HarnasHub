#region Usings

using System.Text.RegularExpressions;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>Accepts only findings whose evidence is in the model input.</summary>
public static partial class AiFindingValidator
{
	#region Public Fields

	/// <summary>Findings kept per player and type.</summary>
	public const int MaxPerType = 3;

	/// <summary>Longest accepted finding text.</summary>
	public const int MaxTextLength = 600;

	#endregion

	#region Public Methods

	/// <summary>Drops findings about unknown players, without evidence, citing anything not in <paramref name="input"/> or
	/// naming a pseudonym in the text; the confidence is lowered when every cited metric is below its minimum sample.</summary>
	public static AiValidationResult Validate(AiMatchInput input, IReadOnlyList<AiFindingDraft> drafts)
	{
		var players = input.Players.ToDictionary(p => p.Player);
		var accepted = new List<AiFindingDraft>();

		foreach (var draft in drafts.OrderByDescending(d => Rank(d.Confidence)))
		{
			if (!players.TryGetValue(draft.Player, out var player)
				|| draft.Type is not ("improve" or "keep")
				|| Rank(draft.Confidence) == 0
				|| string.IsNullOrWhiteSpace(draft.Text) || draft.Text.Length > MaxTextLength || Pseudonym().IsMatch(draft.Text)
				|| draft.Metrics is not { Count: > 0 } || draft.Rounds is not { Count: > 0 })
			{
				continue;
			}

			var cited = draft.Metrics.Distinct().Select(id => player.Metrics.FirstOrDefault(m => m.Id == id)).ToList();
			var rounds = draft.Rounds.Distinct().Order().ToList();
			if (cited.Any(m => m is null) || rounds.Any(number => player.Rounds.All(r => r.Round != number))
				|| accepted.Count(a => a.Player == draft.Player && a.Type == draft.Type) >= MaxPerType)
			{
				continue;
			}

			accepted.Add(draft with
			{
				Text = draft.Text.Trim(),
				Metrics = cited.Select(m => m!.Id).ToList(),
				Rounds = rounds,
				Confidence = cited.All(m => m!.Sample < m.MinimumSample) ? "low" : draft.Confidence
			});
		}

		return new AiValidationResult(accepted, drafts.Count - accepted.Count);
	}

	#endregion

	#region Private Methods

	private static int Rank(string? confidence) => confidence switch { "high" => 3, "medium" => 2, "low" => 1, _ => 0 };

	[GeneratedRegex(@"\bP\d{1,2}\b")]
	private static partial Regex Pseudonym();

	#endregion
}

/// <summary>Verified findings and how many drafts were dropped.</summary>
public record AiValidationResult(IReadOnlyList<AiFindingDraft> Accepted, int Rejected);
