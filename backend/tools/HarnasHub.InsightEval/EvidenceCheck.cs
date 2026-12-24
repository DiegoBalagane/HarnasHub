#region Usings

using System.Globalization;
using System.Text.RegularExpressions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Finds what a model finding claims without support in the data it was given.</summary>
public static partial class EvidenceCheck
{
	#region Public Methods

	/// <summary>True when the player, a cited metric or a cited round isn't in the data, or nothing is cited.</summary>
	public static bool IsFabricated(AiMatchInput input, AiFindingDraft draft)
	{
		var player = input.Players.FirstOrDefault(p => p.Player == draft.Player);
		return player is null
			|| draft.Metrics is not { Count: > 0 } || draft.Rounds is not { Count: > 0 }
			|| draft.Metrics.Any(id => player.Metrics.All(m => m.Id != id))
			|| draft.Rounds.Any(number => player.Rounds.All(r => r.Round != number));
	}

	/// <summary>Numbers in the text that don't follow from the cited metrics and rounds. A hint for the coach, not a verdict:
	/// an exercise may rightly say "10 minut".</summary>
	public static IReadOnlyList<string> NumbersToCheck(AiMatchInput input, AiFindingDraft draft)
	{
		var player = input.Players.First(p => p.Player == draft.Player);
		var supported = new HashSet<decimal>();
		foreach (var metric in player.Metrics.Where(m => draft.Metrics.Contains(m.Id) && m.Sample > 0))
		{
			supported.UnionWith([metric.Numerator, metric.Sample, metric.Sample - metric.Numerator]);
			var ratio = (decimal)metric.Numerator / metric.Sample;
			foreach (var value in new[] { ratio, ratio * 100, 100 - ratio * 100 })
			{
				supported.UnionWith([Math.Floor(value), Math.Ceiling(value)]);
				supported.UnionWith(Enumerable.Range(0, 3).Select(digits => Math.Round(value, digits, MidpointRounding.AwayFromZero)));
			}
		}

		supported.Add(draft.Rounds.Distinct().Count());
		foreach (var round in player.Rounds.Where(r => draft.Rounds.Contains(r.Round)))
		{
			supported.UnionWith([round.Round, round.Kills, round.Assists]);
			if (round.DeathSecond is { } second)
			{
				supported.Add(second);
			}
		}

		return Number().Matches(draft.Text).Select(m => m.Value).Distinct()
			.Where(text => !supported.Contains(decimal.Parse(text.Replace(',', '.'), CultureInfo.InvariantCulture)))
			.ToList();
	}

	#endregion

	#region Private Methods

	// Skips digits glued to letters, such as 1v2 or ak47.
	[GeneratedRegex(@"(?<![\p{L}\d.,])\d+(?:[.,]\d+)?(?![\p{L}\d])")]
	private static partial Regex Number();

	#endregion
}
