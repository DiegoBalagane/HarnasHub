#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

public static partial class MatchInsightRules
{
	#region Private Methods

	private static IEnumerable<MatchInsightDto> OpeningInsights(List<MatchRoundDto> rounds)
	{
		var openings = rounds
			.SelectMany(r => r.Kills.Where(k => k.IsOpening && k.ByUs is not null).Select(k => (Side: r.OurSide!.Value, Round: r.Number, Kill: k, Played: r)))
			.ToList();

		var worstZone = openings
			.Select(o => (o.Side, o.Round, o.Played, o.Kill, Zone: o.Kill.ByUs == true ? o.Kill.KillerZone : o.Kill.VictimZone, Lost: o.Kill.ByUs == false))
			.Where(o => o.Zone is not null)
			.GroupBy(o => (o.Side, o.Zone))
			.Select(g => (g.Key.Side, g.Key.Zone, Total: g.Count(), Lost: g.Count(o => o.Lost),
				LostRounds: g.Where(o => o.Lost).Select(o => o.Round).Distinct().Order().ToList(),
				LostDuels: g.Where(o => o.Lost).Select(o => (o.Played, o.Kill)).ToList()))
			.Where(g => g.Total >= MinZoneSample && (double)g.Lost / g.Total >= 0.6)
			.OrderByDescending(g => (double)g.Lost / g.Total)
			.ThenByDescending(g => g.Total)
			.FirstOrDefault();

		if (worstZone.Zone is not null)
		{
			yield return new MatchInsightDto("opening-zone", InsightTone.Negative,
				$"{Percent(worstZone.Lost, worstZone.Total)} otwarć przegranych na {worstZone.Side} {worstZone.Zone}",
				$"Pierwszy pojedynek rundy na {worstZone.Side} w strefie {worstZone.Zone}: przegrane {worstZone.Lost} z {worstZone.Total}." + OpeningCause(worstZone.LostDuels),
				worstZone.Total)
			{ Rounds = worstZone.LostRounds };
		}

		foreach (var side in openings.GroupBy(o => o.Side))
		{
			var total = side.Count();
			var won = side.Count(o => o.Kill.ByUs == true);
			var rate = (double)won / total;
			if (total < 4 || rate is >= 0.4 and <= 0.6)
			{
				continue;
			}

			var tone = rate > 0.6 ? InsightTone.Positive : InsightTone.Negative;
			yield return new MatchInsightDto($"opening-{side.Key.ToString().ToLowerInvariant()}", tone,
				$"Otwarcia na {side.Key}: {won}/{total}",
				$"Pierwsze zabójstwo rundy na {side.Key} zdobyliście w {Percent(won, total)} rund."
					+ (tone == InsightTone.Negative ? OpeningCause(side.Where(o => o.Kill.ByUs == false).Select(o => (o.Played, o.Kill)).ToList()) : ""), total)
			{
				Rounds = side.Where(o => o.Kill.ByUs == (tone == InsightTone.Positive)).Select(o => o.Round).Distinct().Order().ToList()
			};
		}
	}

	private static IEnumerable<MatchInsightDto> BombInsights(List<MatchRoundDto> rounds)
	{
		var ourPlants = rounds.Where(r => r.OurSide == MapSide.T && r.Bomb is not null).ToList();
		if (ourPlants.Count >= MinSample)
		{
			var won = ourPlants.Count(r => r.WeWon == true);
			var rate = (double)won / ourPlants.Count;
			var tone = rate >= 0.7 ? InsightTone.Positive : rate < 0.5 ? InsightTone.Negative : InsightTone.Neutral;
			yield return new MatchInsightDto("post-plant", tone,
				$"Po plancie: {won}/{ourPlants.Count}", $"Rundy z podłożoną przez Was bombą zamienione na wygraną: {Percent(won, ourPlants.Count)}."
				+ (tone == InsightTone.Positive ? "" : PlantCause(ourPlants) + FirstDeathCause(ourPlants)), ourPlants.Count)
			{ Rounds = Evidence(tone, ourPlants) };
		}

		var retakes = rounds.Where(r => r.OurSide == MapSide.CT && r.Bomb is not null).ToList();
		if (retakes.Count >= MinSample)
		{
			var won = retakes.Count(r => r.WeWon == true);
			var rate = (double)won / retakes.Count;
			var tone = rate >= 0.5 ? InsightTone.Positive : rate < 0.25 ? InsightTone.Negative : InsightTone.Neutral;
			yield return new MatchInsightDto("retakes", tone,
				$"Retake'i: {won}/{retakes.Count}", $"Rundy na CT po plancie rywala, które wygraliście (rozbrojenie, eliminacja lub czas): {won} z {retakes.Count}."
				+ (tone == InsightTone.Positive ? "" : PlantCause(retakes) + FirstDeathCause(retakes)), retakes.Count)
			{ Rounds = Evidence(tone, retakes) };
		}
	}

	#endregion
}
