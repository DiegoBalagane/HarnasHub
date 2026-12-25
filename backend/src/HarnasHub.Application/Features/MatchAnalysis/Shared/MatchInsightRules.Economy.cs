#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

public static partial class MatchInsightRules
{
	#region Private Methods

	private static IEnumerable<MatchInsightDto> BuyTypeInsights(List<MatchRoundDto> rounds)
	{
		foreach (var group in rounds.Where(r => r.OurEconomy is { BuyType: not BuyType.Pistol }).GroupBy(r => r.OurEconomy!.BuyType))
		{
			var total = group.Count();
			var won = group.Count(r => r.WeWon == true);
			var rate = (double)won / total;

			if (group.Key == BuyType.Full)
			{
				if (total >= 4 && rate < 0.5)
				{
					yield return new MatchInsightDto("buy-full", InsightTone.Negative, $"Pełne zakupy: tylko {won}/{total}",
						$"Na pełnym zakupie wygraliście {Percent(won, total)} rund — przy pełnym ekwipunku to za mało.", total)
					{ Rounds = Evidence(InsightTone.Negative, group) };
				}

				continue;
			}

			if (total < MinSample)
			{
				continue;
			}

			var tone = won == 0 && total >= 3 ? InsightTone.Negative : rate >= 0.5 ? InsightTone.Positive : InsightTone.Neutral;
			yield return new MatchInsightDto($"buy-{group.Key.ToString().ToLowerInvariant()}", tone,
				$"{BuyTitle(group.Key)}: {won} z {total} wygranych",
				$"Rundy, w których kupiliście {BuyName(group.Key)}: wygrane {won} z {total} ({Percent(won, total)}).", total)
			{ Rounds = Evidence(tone, group) };
		}
	}

	private static IEnumerable<MatchInsightDto> PistolInsights(List<MatchRoundDto> rounds)
	{
		var pistols = rounds.Where(r => BuyTypeClassifier.IsPistolRound(r.Number)).ToList();
		if (pistols.Count == 0)
		{
			yield break;
		}

		var won = pistols.Count(r => r.WeWon == true);
		var details = pistols.Select(r =>
		{
			var followUps = rounds.Where(n => n.Number > r.Number && n.Number <= r.Number + 2).ToList();
			var converted = followUps.Count(n => n.WeWon == r.WeWon);
			var followUp = followUps.Count == 0 ? "" : r.WeWon == true
				? $", potem {converted}/{followUps.Count} wygranych"
				: $", potem {converted}/{followUps.Count} przegranych";
			return $"R{r.Number} ({r.OurSide}): {(r.WeWon == true ? "wygrana" : "przegrana")}{followUp}";
		});

		var tone = won == pistols.Count ? InsightTone.Positive : won == 0 ? InsightTone.Negative : InsightTone.Neutral;
		yield return new MatchInsightDto("pistols", tone, $"Pistolówki: {won}/{pistols.Count}", string.Join("; ", details) + ".", pistols.Count)
		{ Rounds = Evidence(tone, pistols) };
	}

	private static IEnumerable<MatchInsightDto> AntiEcoInsights(List<MatchRoundDto> rounds)
	{
		var antiEcos = rounds
			.Where(r => r.OpponentEconomy?.BuyType is BuyType.Eco or BuyType.SemiEco && r.OurEconomy?.BuyType is BuyType.Force or BuyType.Full)
			.ToList();
		if (antiEcos.Count < MinSample)
		{
			yield break;
		}

		var lost = antiEcos.Count(r => r.WeWon == false);
		var lostRounds = string.Join(", ", antiEcos.Where(r => r.WeWon == false).Select(r => $"R{r.Number}"));
		var tone = lost > 0 ? InsightTone.Negative : InsightTone.Positive;
		var insight = lost > 0
			? new MatchInsightDto("anti-eco", tone, $"Przegrane anty-eco: {lost}/{antiEcos.Count}",
				$"Rundy, w których rywal oszczędzał, a Wy mieliście zakup, przegrane: {lostRounds}.", antiEcos.Count)
			: new MatchInsightDto("anti-eco", tone, $"Anty-eco: {antiEcos.Count}/{antiEcos.Count}",
				"Każda runda przeciwko oszczędzającemu rywalowi wygrana.", antiEcos.Count);
		yield return insight with { Rounds = Evidence(tone, antiEcos) };
	}

	private static string BuyTitle(BuyType buyType) => buyType switch
	{
		BuyType.Eco => "Eco",
		BuyType.SemiEco => "Semi-eco",
		BuyType.Force => "Force buy",
		BuyType.Full => "Pełny zakup",
		_ => "Pistolety"
	};

	private static string BuyName(BuyType buyType) => buyType switch
	{
		BuyType.Eco => "eco",
		BuyType.SemiEco => "semi-eco",
		BuyType.Force => "force buyu",
		BuyType.Full => "pełnym zakupie",
		_ => "pistoletach"
	};

	#endregion
}
