#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

public static partial class MatchInsightRules
{
	#region Private Methods

	private static IEnumerable<MatchInsightDto> TradeInsights(List<MatchRoundDto> rounds)
	{
		var deaths = rounds.SelectMany(r => r.Kills.Where(k => k.ByUs == false).Select(k => (Round: r, Death: k))).ToList();
		if (deaths.Count < MinTradeDeaths)
		{
			yield break;
		}

		var untraded = deaths.Where(d => !IsTraded(d.Round, d.Death)).ToList();
		var traded = deaths.Count - untraded.Count;
		var rate = (double)traded / deaths.Count;
		if (rate is > PoorTradeRate and < GoodTradeRate)
		{
			yield break;
		}

		var tone = rate >= GoodTradeRate ? InsightTone.Positive : InsightTone.Negative;
		var worst = untraded.GroupBy(d => d.Death.VictimName).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault();
		var detail = $"Pomszczone w ciągu {TradeAnalyzer.WindowSeconds:0} s: {traded} z {deaths.Count} zgonów ({Percent(traded, deaths.Count)}).";
		if (tone == InsightTone.Negative && worst is not null)
		{
			detail += $" Najczęściej bez pomsty: {worst.Key} ({worst.Count()}).";
		}

		yield return new MatchInsightDto("trades", tone, $"Pomszczanie: {traded}/{deaths.Count}", detail, deaths.Count)
		{
			Rounds = (tone == InsightTone.Negative ? untraded : deaths.Except(untraded))
				.Select(d => d.Round.Number).Distinct().Order().ToList()
		};
	}

	private static IEnumerable<MatchInsightDto> ClutchInsights(List<MatchRoundDto> rounds)
	{
		var clutches = rounds.Where(r => r.OurClutch is not null).ToList();
		if (clutches.Count < MinClutches)
		{
			yield break;
		}

		var won = clutches.Count(r => r.WeWon == true);
		var rate = (double)won / clutches.Count;
		if (rate is > PoorClutchRate and < GoodClutchRate)
		{
			yield break;
		}

		var tone = rate >= GoodClutchRate ? InsightTone.Positive : InsightTone.Negative;
		var most = clutches.GroupBy(r => r.OurClutch!.Name).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First();
		yield return new MatchInsightDto("clutches", tone, $"Clutche: {won}/{clutches.Count}",
			$"Sytuacje 1 na X wygrane: {won} z {clutches.Count}. Najczęściej: {most.Key} ({most.Count(r => r.WeWon == true)}/{most.Count()}).",
			clutches.Count)
		{ Rounds = Evidence(tone, clutches) };
	}

	private static IEnumerable<MatchInsightDto> EntryInsights(List<MatchRoundDto> rounds)
	{
		var duels = rounds
			.SelectMany(r => r.Kills
				.Where(k => k.IsOpening && k.ByUs is not null)
				.Select(k => (Round: r.Number, Player: k.ByUs == true ? k.KillerName! : k.VictimName, Won: k.ByUs == true)))
			.GroupBy(d => d.Player)
			.Where(g => g.Count() >= MinEntryDuels)
			.Select(g => (Name: g.Key, Duels: g.ToList(), Rate: (double)g.Count(d => d.Won) / g.Count()))
			.ToList();

		var worst = duels.Where(d => d.Rate <= PoorEntryRate).OrderBy(d => d.Rate).ThenByDescending(d => d.Duels.Count).FirstOrDefault();
		if (worst.Name is null)
		{
			yield break;
		}

		var won = worst.Duels.Count(d => d.Won);
		yield return new MatchInsightDto("entry-player", InsightTone.Negative,
			$"Wejścia – {worst.Name}: {won}/{worst.Duels.Count}",
			$"Pierwsze pojedynki rund z udziałem gracza {worst.Name}: wygrane {won} z {worst.Duels.Count}.", worst.Duels.Count)
		{ Rounds = worst.Duels.Where(d => !d.Won).Select(d => d.Round).Distinct().Order().ToList() };
	}

	// Same meaning as TradeAnalyzer: a teammate of the victim kills the killer within the window.
	private static bool IsTraded(MatchRoundDto round, MatchKillDto death) =>
		round.Kills.Any(k => k != death
			&& k.ByUs == true
			&& k.VictimSteamId64 == death.KillerSteamId64
			&& k.SecondsIntoRound >= death.SecondsIntoRound
			&& k.SecondsIntoRound - death.SecondsIntoRound <= TradeAnalyzer.WindowSeconds);

	#endregion
}
