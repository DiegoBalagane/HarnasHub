#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

// Insights made of a comparison with pro teams, and the plain numbers one match is too short to judge.
public static partial class MatchInsightRules
{
	#region Private Methods

	private static IEnumerable<MatchInsightDto> ComparisonInsights(
		IReadOnlyList<TeamComparison> comparisons, List<MatchRoundDto> rounds)
	{
		foreach (var comparison in comparisons)
		{
			var verdict = comparison.Dto.Verdict;
			if (verdict is not (ProVerdict.Better or ProVerdict.Worse or ProVerdict.Different))
			{
				continue;
			}

			var tone = verdict switch
			{
				ProVerdict.Better => InsightTone.Positive,
				ProVerdict.Worse => InsightTone.Negative,
				_ => InsightTone.Neutral
			};
			var detail = ProInsightTexts.Detail(comparison.Ours, comparison.Pro, verdict)
				+ (verdict == ProVerdict.Worse ? Cause(comparison.Ours, rounds) : "");

			yield return new MatchInsightDto(
				comparison.Dto.Code, tone, ProInsightTexts.Headline(comparison.Ours), detail, comparison.Ours.Sample)
			{
				Rounds = comparison.Dto.Rounds,
				Comparison = comparison.Dto
			};
		}
	}

	// What the timeline shows about the rounds behind a problem.
	private static string Cause(OurTeamValue ours, List<MatchRoundDto> rounds)
	{
		var side = rounds.Where(r => r.OurSide == ours.Side).ToList();

		switch (ours.Measure.Code)
		{
			case TeamMeasures.FullBuy:
				return FirstDeathCause(side.Where(r => r.OurEconomy?.BuyType == BuyType.Full));
			case TeamMeasures.Openings:
				return OpeningCause(side
					.SelectMany(r => r.Kills.Where(k => k.IsOpening && k.ByUs == false).Select(k => (Round: r, Kill: k)))
					.ToList());
			case TeamMeasures.AfterPlant or TeamMeasures.Retake:
				var planted = side.Where(r => r.Bomb is not null).ToList();
				return PlantCause(planted) + FirstDeathCause(planted);
			case TeamMeasures.Traded:
				var worst = side
					.SelectMany(r => r.Kills.Where(k => k.ByUs == false && !IsTraded(r, k)))
					.GroupBy(k => k.VictimName)
					.OrderByDescending(g => g.Count())
					.ThenBy(g => g.Key)
					.FirstOrDefault();
				return worst is null ? "" : $" Najczęściej bez pomsty: {worst.Key} ({worst.Count()}).";
			default:
				return "";
		}
	}

	// One match holds too few of these to judge them, so they are shown over both sides without a tone.
	private static IEnumerable<MatchInsightDto> MapOnlyFacts(
		IReadOnlyList<TeamComparison> comparisons, List<MatchRoundDto> rounds)
	{
		foreach (var group in comparisons.Where(c => !c.Ours.Measure.RatedInMatch).GroupBy(c => c.Ours.Measure))
		{
			var won = group.Sum(c => c.Ours.Count);
			var total = group.Sum(c => c.Ours.Sample);
			var measure = group.Key;
			if (total < (measure.Code == TeamMeasures.Pistol ? 1 : MinSample))
			{
				continue;
			}

			var numbers = group.SelectMany(c => c.Dto.Rounds).Distinct().Order().ToList();
			var sample = rounds.Where(r => numbers.Contains(r.Number)).ToList();
			var detail = measure.Code switch
			{
				TeamMeasures.Pistol => PistolDetail(sample, rounds),
				TeamMeasures.Clutch => ClutchDetail(sample, won, total),
				_ => $"Wygrane rundy: {won} z {total} ({Percent(won, total)})." + FirstDeathCause(sample)
			};

			yield return new MatchInsightDto(measure.Code, InsightTone.Neutral, $"{measure.Title}: {won} z {total}", detail, total)
			{
				Rounds = numbers
			};
		}
	}

	private static string PistolDetail(List<MatchRoundDto> pistols, List<MatchRoundDto> rounds)
	{
		var details = pistols.Select(r =>
		{
			var followUps = rounds.Where(n => n.Number > r.Number && n.Number <= r.Number + 2).ToList();
			var lostAfter = string.Join(", ", followUps.Where(n => n.WeWon == false).Select(n => $"R{n.Number}"));
			var followUp = followUps.Count == 0 ? ""
				: lostAfter.Length == 0 ? ", kolejne rundy też wzięliśmy"
				: $", po niej przegraliśmy {lostAfter}";
			return $"R{r.Number} ({r.OurSide}): {(r.WeWon == true ? "wygrana" : "przegrana")}{followUp}";
		});

		return string.Join("; ", details) + "." + FirstDeathCause(pistols);
	}

	private static string ClutchDetail(List<MatchRoundDto> clutches, int won, int total)
	{
		var most = clutches
			.Where(r => r.OurClutch is not null)
			.GroupBy(r => r.OurClutch!.Name)
			.OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key)
			.FirstOrDefault();

		return $"Sytuacje 1 na X wygrane: {won} z {total}."
			+ (most is null ? "" : $" Najczęściej: {most.Key} ({most.Count(r => r.WeWon == true)}/{most.Count()}).");
	}

	#endregion
}
