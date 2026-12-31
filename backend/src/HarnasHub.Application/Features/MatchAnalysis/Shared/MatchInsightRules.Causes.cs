#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

// What the timeline itself shows about lost rounds. Every sentence is a count of recorded events; where the data is
// missing or no player stands out, nothing is said.
public static partial class MatchInsightRules
{
	#region Private Methods

	// Who died first in the lost rounds of a buy, pistol or bomb conclusion.
	private static string FirstDeathCause(IEnumerable<MatchRoundDto> sample)
	{
		var lost = sample.Where(r => r.WeWon == false).ToList();
		var firstDeaths = lost
			.Select(r => (r.Number, Death: r.Kills.FirstOrDefault(k => k.IsOpening && k.ByUs == false)))
			.Where(d => d.Death is not null)
			.Select(d => (Player: d.Death!.VictimName, Round: d.Number))
			.ToList();
		if (firstDeaths.Count == 0)
		{
			return "";
		}

		return $" W {firstDeaths.Count} z {lost.Count} przegranych rywal zdobył pierwsze zabójstwo."
			+ Leading(firstDeaths, "Najczęściej ginął wtedy jako pierwszy");
	}

	// How the lost opening duels went: who took them, whether they were avenged, whether an AWP did it.
	private static string OpeningCause(IReadOnlyList<(MatchRoundDto Round, MatchKillDto Kill)> lost)
	{
		if (lost.Count == 0)
		{
			return "";
		}

		var untraded = lost.Count(d => !IsTraded(d.Round, d.Kill));
		var awp = lost.Count(d => string.Equals(d.Kill.Weapon, "awp", StringComparison.OrdinalIgnoreCase));
		return Leading(lost.Select(d => (d.Kill.VictimName, d.Round.Number)).ToList(), "Najczęściej ginął")
			+ (untraded > 0 ? $" Bez pomsty: {untraded} z {lost.Count} tych śmierci." : "")
			+ (awp >= 2 ? $" Od AWP: {awp} z {lost.Count}." : "");
	}

	// Numbers on both sides at the moment of the plant in the lost rounds, when the economy tells the team sizes.
	private static string PlantCause(IEnumerable<MatchRoundDto> planted)
	{
		var lost = planted.Where(r => r.WeWon == false).OrderBy(r => r.Number).ToList();
		var states = lost
			.Where(r => r.OurEconomy is not null && r.OpponentEconomy is not null)
			.Select(r => (r.Number, Difference: AliveAtPlant(r, r.OurEconomy!) - AliveAtPlant(r, r.OpponentEconomy!)))
			.ToList();

		var parts = new[] { ("mieliście przewagę liczebną", 1), ("równe siły", 0), ("było Was mniej", -1) }
			.Select(p => (Text: p.Item1, Rounds: states.Where(s => Math.Sign(s.Difference) == p.Item2).Select(s => s.Number).ToList()))
			.Where(p => p.Rounds.Count > 0)
			.Select(p => $"{p.Text} w {p.Rounds.Count} ({RoundList(p.Rounds)})")
			.ToList();
		var counted = parts.Count == 0 ? "" : $" W chwili plantu w przegranych: {string.Join(", ", parts)}.";

		var defused = lost.Where(r => r.OurSide == MapSide.T && r.Bomb!.Defused).Select(r => r.Number).ToList();
		return counted + (defused.Count > 0 ? $" Bomba rozbrojona: {defused.Count} ({RoundList(defused)})." : "");
	}

	private static int AliveAtPlant(MatchRoundDto round, MatchTeamEconomyDto team) =>
		team.Players - round.Kills.Count(k => k.VictimSide == team.Side && k.SecondsIntoRound < round.Bomb!.PlantSecondsIntoRound);

	// A player is named only when they stand out: at least twice and more often than anybody else.
	private static string Leading(IReadOnlyList<(string Player, int Round)> deaths, string lead)
	{
		var ranked = deaths.GroupBy(d => d.Player).OrderByDescending(g => g.Count()).ToList();
		if (ranked.Count == 0 || ranked[0].Count() < 2 || (ranked.Count > 1 && ranked[1].Count() == ranked[0].Count()))
		{
			return "";
		}

		return $" {lead}: {ranked[0].Key} ({ranked[0].Count()}: {RoundList(ranked[0].Select(d => d.Round))}).";
	}

	private static string RoundList(IEnumerable<int> numbers) => string.Join(", ", numbers.Order().Select(n => $"R{n}"));

	// Same meaning as TradeAnalyzer: a teammate of the victim kills the killer within the window.
	private static bool IsTraded(MatchRoundDto round, MatchKillDto death) =>
		round.Kills.Any(k => k != death
			&& k.ByUs == true
			&& k.VictimSteamId64 == death.KillerSteamId64
			&& k.SecondsIntoRound >= death.SecondsIntoRound
			&& k.SecondsIntoRound - death.SecondsIntoRound <= TradeAnalyzer.WindowSeconds);

	#endregion
}
