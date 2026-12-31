#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>Builds a match summary from the rule insights and the coaches' ratings of each insight type.</summary>
public static class MatchSummaryBuilder
{
	#region Public Fields

	/// <summary>Longest "went well" and "went badly" list.</summary>
	public const int MaxPerList = 5;

	/// <summary>Most exercises suggested after one match.</summary>
	public const int MaxPractice = 3;

	#endregion

	#region Public Methods

	/// <summary>Ranks the insights by score; <paramref name="ratings"/> holds the verdict counts per insight code.</summary>
	public static MatchSummaryDto Build(
		LoadedMatchTimeline match, ProReference pro, IReadOnlyDictionary<string, InsightRatingTally> ratings)
	{
		var timeline = MatchTimelineMapper.Map(match.Stored, match.OurTeam.ToList());
		if (!timeline.OurTeamResolved)
		{
			return new MatchSummaryDto(MatchSummaryStatus.TeamUnknown, MatchInsightRules.Version, null, [], [], [])
			{
				ProStatus = pro.Status
			};
		}

		var result = MatchInsightRules.Analyze(match, pro);
		var insights = result.Insights;
		var badly = Rank(insights, InsightTone.Negative, ratings);

		return new MatchSummaryDto(
			MatchSummaryStatus.Ready,
			MatchInsightRules.Version,
			Overview(timeline),
			Rank(insights, InsightTone.Positive, ratings).Take(MaxPerList).ToList(),
			badly.Take(MaxPerList).ToList(),
			Practice(badly))
		{
			Comparisons = result.Comparisons,
			ProStatus = pro.Status
		};
	}

	#endregion

	#region Private Methods

	private static List<SummaryInsightDto> Rank(
		IReadOnlyList<MatchInsightDto> insights, InsightTone tone, IReadOnlyDictionary<string, InsightRatingTally> ratings) =>
		insights
			.Where(i => i.Tone == tone)
			.Select(i => (Insight: i, Tally: ratings.GetValueOrDefault(i.Code) ?? InsightRatingTally.None))
			.OrderByDescending(x => InsightWeightRules.Score(x.Insight.Rounds.Count, x.Tally))
			// Won rounds depend on the rival more than how we play does.
			.ThenByDescending(x => InsightPracticeCatalog.IsBehaviour(x.Insight.Code))
			.ThenByDescending(x => x.Insight.SampleSize)
			.ThenBy(x => x.Insight.Code, StringComparer.Ordinal)
			.Select(x => new SummaryInsightDto(x.Insight.Code, x.Insight.Tone, x.Insight.Title, x.Insight.Detail,
				x.Insight.SampleSize, x.Insight.Rounds, InsightWeightRules.Weight(x.Tally), x.Tally)
			{ Comparison = x.Insight.Comparison })
			.ToList();

	private static List<PracticeItemDto> Practice(IReadOnlyList<SummaryInsightDto> ranked) =>
		ranked
			.Select(i => (Insight: i, Practice: InsightPracticeCatalog.Find(i.Code)))
			.Where(x => x.Practice is not null)
			.DistinctBy(x => x.Practice!.Topic)
			.Take(MaxPractice)
			.Select(x => new PracticeItemDto(x.Insight.Code, x.Practice!.Title, x.Practice.Exercise, x.Insight.Title, x.Insight.Rounds))
			.ToList();

	private static string? Overview(MatchTimelineDto timeline)
	{
		var rounds = timeline.Rounds.Where(r => r.WeWon is not null && r.OurSide is not null).ToList();
		if (rounds.Count == 0)
		{
			return null;
		}

		var sides = new[] { MapSide.T, MapSide.CT }
			.Select(side => (Side: side, Rounds: rounds.Where(r => r.OurSide == side).ToList()))
			.Where(s => s.Rounds.Count > 0)
			.Select(s => $"{s.Side}: {Tally(s.Rounds)}");

		return $"Wygrane rundy: {Tally(rounds)} ({string.Join(", ", sides)}).";
	}

	private static string Tally(List<MatchRoundDto> rounds) => $"{rounds.Count(r => r.WeWon == true)} z {rounds.Count}";

	#endregion
}
