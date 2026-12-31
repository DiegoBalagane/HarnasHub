namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

// Facts with no pro counterpart: shown without a tone.
public static partial class MatchInsightRules
{
	#region Private Methods

	// Where the most opening duels are lost.
	private static IEnumerable<MatchInsightDto> OpeningZoneFact(List<MatchRoundDto> rounds)
	{
		var worst = rounds
			.SelectMany(r => r.Kills.Where(k => k.IsOpening && k.ByUs is not null).Select(k => (Side: r.OurSide!.Value, Played: r, Kill: k)))
			.Select(o => (o.Side, o.Played, o.Kill, Zone: o.Kill.ByUs == true ? o.Kill.KillerZone : o.Kill.VictimZone, Lost: o.Kill.ByUs == false))
			.Where(o => o.Zone is not null)
			.GroupBy(o => (o.Side, o.Zone))
			.Select(g => (g.Key.Side, g.Key.Zone, Total: g.Count(), Lost: g.Where(o => o.Lost).Select(o => (o.Played, o.Kill)).ToList()))
			.Where(g => g.Lost.Count >= MinSample)
			.OrderByDescending(g => g.Lost.Count)
			.ThenBy(g => g.Total)
			.ThenBy(g => g.Zone)
			.FirstOrDefault();

		if (worst.Zone is null)
		{
			yield break;
		}

		yield return new MatchInsightDto("opening-zone", InsightTone.Neutral,
			$"Najwięcej pierwszych pojedynków tracicie w: {worst.Side} {worst.Zone}",
			$"Pierwszy pojedynek rundy na {worst.Side} w strefie {worst.Zone}: przegrane {worst.Lost.Count} z {worst.Total}."
				+ OpeningCause(worst.Lost),
			worst.Total)
		{ Rounds = worst.Lost.Select(d => d.Played.Number).Distinct().Order().ToList() };
	}

	// Who takes most of the opening duels, and how they go.
	private static IEnumerable<MatchInsightDto> EntryFact(List<MatchRoundDto> rounds)
	{
		var busiest = rounds
			.SelectMany(r => r.Kills
				.Where(k => k.IsOpening && k.ByUs is not null)
				.Select(k => (Round: r.Number, Player: k.ByUs == true ? k.KillerName! : k.VictimName, Won: k.ByUs == true)))
			.GroupBy(d => d.Player)
			.Where(g => g.Count() >= MinEntryDuels)
			.OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key)
			.FirstOrDefault();

		if (busiest is null)
		{
			yield break;
		}

		var won = busiest.Count(d => d.Won);
		yield return new MatchInsightDto("entry-player", InsightTone.Neutral,
			$"Wejścia – {busiest.Key}: {won}/{busiest.Count()}",
			$"Pierwsze pojedynki rund z udziałem gracza {busiest.Key}: wygrane {won} z {busiest.Count()}.", busiest.Count())
		{ Rounds = busiest.Select(d => d.Round).Distinct().Order().ToList() };
	}

	#endregion
}
