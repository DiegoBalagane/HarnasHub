#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Every insight and every comparison of one match.</summary>
public record MatchRuleResult(IReadOnlyList<MatchInsightDto> Insights, IReadOnlyList<ProTeamComparison> Comparisons);

/// <summary>Deterministic insights from one match timeline. "Good" and "bad" come only from comparing our team with pro
/// teams (<see cref="ProVerdictRules"/>); without pro values everything here is a plain fact.</summary>
public static partial class MatchInsightRules
{
	#region Public Fields

	/// <summary>Version of these rules, stored with every coach rating; bump it whenever a meaning or a text changes.</summary>
	public const int Version = 4;

	/// <summary>Code of the notice shown when our team is unknown — not a conclusion, so it cannot be rated.</summary>
	public const string TeamUnknownCode = "team-unknown";

	/// <summary>Upper bound of insights returned for one match.</summary>
	public const int MaxInsights = 6;

	/// <summary>Minimum rounds/duels a plain fact needs before it is shown.</summary>
	public const int MinSample = 2;

	/// <summary>Insights resting on fewer rounds, duels or deaths than this are marked as a small sample.</summary>
	public const int SmallSampleSize = 5;

	/// <summary>Opening duels one player needs before they are listed.</summary>
	public const int MinEntryDuels = 4;

	#endregion

	#region Public Methods

	/// <summary>Builds up to <see cref="MaxInsights"/> insights, negative first, then positive, then neutral.</summary>
	public static IReadOnlyList<MatchInsightDto> Build(LoadedMatchTimeline match, ProReference pro) =>
		BuildAll(match, pro).Take(MaxInsights).ToList();

	/// <summary>Builds every insight the rules find, in the same order as <see cref="Build"/> but without its cap.</summary>
	public static IReadOnlyList<MatchInsightDto> BuildAll(LoadedMatchTimeline match, ProReference pro) =>
		Analyze(match, pro).Insights;

	/// <summary>The insights together with the comparisons they come from, including the ones that say nothing.</summary>
	public static MatchRuleResult Analyze(LoadedMatchTimeline match, ProReference pro)
	{
		var timeline = MatchTimelineMapper.Map(match.Stored, match.OurTeam.ToList());
		if (!timeline.OurTeamResolved)
		{
			return new MatchRuleResult(
				[new MatchInsightDto(TeamUnknownCode, InsightTone.Neutral, "Nie rozpoznano naszej drużyny",
					"Żaden gracz z demki nie ma połączonego konta Steam, a wynik nie wskazał drużyny — poproś graczy o połączenie konta Steam w ustawieniach.", 0)],
				[]);
		}

		var rounds = timeline.Rounds.Where(r => r.WeWon is not null && r.OurSide is not null).ToList();
		var events = TeamStatCalculator.Compute(match.Stored.Timeline, match.OurTeam.ToHashSet());
		var comparisons = TeamComparisonBuilder.Build(events, pro, ComparisonScope.Match);

		var insights = ComparisonInsights(comparisons, rounds)
			.Concat(MapOnlyFacts(comparisons, rounds))
			.Concat(OpeningZoneFact(rounds))
			.Concat(EntryFact(rounds))
			.OrderBy(i => i.Tone switch { InsightTone.Negative => 0, InsightTone.Positive => 1, _ => 2 })
			.ThenByDescending(i => i.SampleSize)
			.ToList();

		return new MatchRuleResult(insights, comparisons.Select(c => c.Dto).ToList());
	}

	#endregion

	#region Private Methods

	private static string Percent(int part, int total) => $"{Math.Round(100.0 * part / Math.Max(total, 1))}%";

	#endregion
}
