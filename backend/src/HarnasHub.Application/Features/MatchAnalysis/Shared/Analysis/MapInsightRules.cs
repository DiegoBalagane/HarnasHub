#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

/// <summary>Polish insights over a map's multi-match aggregates. "Good" and "bad" come only from comparing our team with
/// pro teams; side balance, bombsite choice, opening zones and clutchers are plain facts.</summary>
public static class MapInsightRules
{
	#region Public Fields

	/// <summary>Upper bound of insights returned.</summary>
	public const int MaxInsights = 8;

	/// <summary>Minimum rounds on each side before the two are put next to each other.</summary>
	public const int MinRounds = 6;

	/// <summary>Minimum lost or won duels in a zone before it is named.</summary>
	public const int MinEvents = 4;

	#endregion

	#region Public Methods

	/// <summary>Builds up to <see cref="MaxInsights"/> insights, negative first, then positive, then neutral.</summary>
	public static IReadOnlyList<MatchInsightDto> Build(
		MapAnalyticsDto data, IReadOnlyList<TeamComparison> comparisons, ProReference pro)
	{
		if (data.MatchesAnalyzed == 0)
		{
			return [];
		}

		return ComparisonInsights(comparisons)
			.Concat(SideFacts(data))
			.Concat(SiteFacts(data, pro))
			.Concat(OpeningFacts(data))
			.Concat(ClutchFacts(data))
			.OrderBy(i => i.Tone switch { InsightTone.Negative => 0, InsightTone.Positive => 1, _ => 2 })
			.ThenByDescending(i => i.SampleSize)
			.Take(MaxInsights)
			.ToList();
	}

	#endregion

	#region Private Methods

	private static IEnumerable<MatchInsightDto> ComparisonInsights(IReadOnlyList<TeamComparison> comparisons) =>
		comparisons
			.Where(c => c.Dto.Verdict is ProVerdict.Better or ProVerdict.Worse or ProVerdict.Different)
			.Select(c => new MatchInsightDto(
				c.Dto.Code,
				c.Dto.Verdict switch
				{
					ProVerdict.Better => InsightTone.Positive,
					ProVerdict.Worse => InsightTone.Negative,
					_ => InsightTone.Neutral
				},
				ProInsightTexts.Headline(c.Ours),
				ProInsightTexts.Detail(c.Ours, c.Pro, c.Dto.Verdict),
				c.Ours.Sample)
			{ Comparison = c.Dto });

	private static IEnumerable<MatchInsightDto> SideFacts(MapAnalyticsDto data)
	{
		if (data.TSide.Total < MinRounds || data.CtSide.Total < MinRounds)
		{
			yield break;
		}

		yield return new MatchInsightDto("side-imbalance", InsightTone.Neutral,
			$"Strony: T {data.TSide.Won} z {data.TSide.Total}, CT {data.CtSide.Won} z {data.CtSide.Total}",
			$"Na tej mapie wygrywacie {Percent(data.TSide)} rund na T i {Percent(data.CtSide)} na CT.",
			data.TSide.Total + data.CtSide.Total);
	}

	private static IEnumerable<MatchInsightDto> SiteFacts(MapAnalyticsDto data, ProReference pro)
	{
		var known = data.TSites.Where(s => s.Site is not null).ToList();
		var total = known.Sum(s => s.Total);
		if (total < MinRounds)
		{
			yield break;
		}

		var top = known.OrderByDescending(s => s.Total).First();
		var reference = pro.Find(TeamMeasures.PlantSite, MapSide.T).FirstOrDefault();
		var proSplit = reference is null ? "" : $" U pro na A trafia {ProInsightTexts.Percent(reference.Value)} bomb.";

		yield return new MatchInsightDto("site-preference", InsightTone.Neutral,
			$"Planty na {top.Site}: {top.Total} z {total}",
			$"{Percent(top.Total, total)} podłożeń bomby na T to site {top.Site} (wygrane {Percent(top.Won, top.Total)})." + proSplit,
			total);
	}

	private static IEnumerable<MatchInsightDto> OpeningFacts(MapAnalyticsDto data)
	{
		var zones = data.Openings.Where(o => o.Zone is not null).ToList();
		var worst = zones.Where(o => o.Lost >= MinEvents).OrderByDescending(o => o.Lost).ThenBy(o => o.Won).FirstOrDefault();
		if (worst is not null)
		{
			yield return new MatchInsightDto("opening-worst", InsightTone.Neutral,
				$"Najwięcej pierwszych pojedynków tracicie w: {worst.Side} {worst.Zone}",
				$"Otwierające pojedynki na {worst.Side} w strefie {worst.Zone}: przegrane {worst.Lost} z {worst.Won + worst.Lost}.",
				worst.Won + worst.Lost);
		}

		var best = zones.Where(o => o.Won >= MinEvents).OrderByDescending(o => o.Won).ThenBy(o => o.Lost).FirstOrDefault();
		if (best is not null)
		{
			yield return new MatchInsightDto("opening-best", InsightTone.Neutral,
				$"Najwięcej pierwszych pojedynków wygrywacie w: {best.Side} {best.Zone}",
				$"Otwierające pojedynki na {best.Side} w strefie {best.Zone}: wygrane {best.Won} z {best.Won + best.Lost}.",
				best.Won + best.Lost);
		}
	}

	private static IEnumerable<MatchInsightDto> ClutchFacts(MapAnalyticsDto data)
	{
		var top = data.TopClutchers.FirstOrDefault(c => c.Won >= 2);
		if (top is not null)
		{
			yield return new MatchInsightDto("clutcher", InsightTone.Neutral, $"Najwięcej clutchy: {top.Name}",
				$"{top.Name} wygrał {top.Won} z {top.Attempts} clutchy na tej mapie.", top.Attempts);
		}
	}

	private static string Percent(WinRateDto rate) => Percent(rate.Won, rate.Total);

	private static string Percent(int part, int total) => $"{Math.Round(100.0 * part / Math.Max(total, 1))}%";

	#endregion
}
