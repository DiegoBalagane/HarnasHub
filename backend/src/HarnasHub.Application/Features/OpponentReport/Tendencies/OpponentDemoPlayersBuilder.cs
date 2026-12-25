#region Usings

using HarnasHub.Application.Features.OpponentReport.Shared;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Tendencies;

/// <summary>One opponent player across every counted demo; <paramref name="MatchesAgainstUs"/> counts our matches they played.</summary>
public record OpponentDemoPlayerDto(
	string SteamId64,
	string Name,
	int Rounds,
	int Demos,
	int MatchesAgainstUs,
	List<string> Maps,
	int Kills,
	int OpeningDuels,
	int OpeningWins,
	int AwpKills,
	int ClutchAttempts,
	int ClutchWins,
	DateTime? LastSeenAtUtc,
	FaceitPlayerDto? Faceit);

/// <summary>Pure per-SteamID totals of the opponent's players, without our own roster and without a minimum of rounds.</summary>
public static class OpponentDemoPlayersBuilder
{
	#region Public Methods

	/// <summary>Players of the counted sources, most rounds first; names must already be resolved in the facts.</summary>
	public static List<OpponentDemoPlayerDto> Build(
		IEnumerable<OpponentFactsItem> included,
		IReadOnlySet<long> ourSteamIds,
		IReadOnlyDictionary<long, FaceitPlayerDto> faceit) =>
		included
			.Where(i => i.Facts is not null)
			.SelectMany(i => i.Facts!.Players.Select(p => (Item: i, Player: p)))
			.Where(x => x.Player.SteamId64 != 0 && !ourSteamIds.Contains(x.Player.SteamId64))
			.GroupBy(x => x.Player.SteamId64)
			.Select(g => new OpponentDemoPlayerDto(
				g.Key.ToString(),
				g.First().Player.Name,
				g.Sum(x => x.Player.Rounds),
				g.Count(),
				g.Count(x => x.Item.Kind == OpponentSourceKind.Match),
				g.Where(x => x.Item.Map is not null).Select(x => x.Item.Map!.Value.ToString()).Distinct().Order(StringComparer.Ordinal).ToList(),
				g.Sum(x => x.Player.Kills),
				g.Sum(x => x.Player.OpeningKills + x.Player.OpeningDeaths),
				g.Sum(x => x.Player.OpeningKills),
				g.Sum(x => x.Player.AwpKills),
				g.Sum(x => x.Player.ClutchAttempts),
				g.Sum(x => x.Player.ClutchWins),
				g.Max(x => x.Item.PlayedAtUtc),
				faceit.GetValueOrDefault(g.Key)))
			.OrderByDescending(p => p.Rounds)
			.ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();

	#endregion
}
