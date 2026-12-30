#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

/// <summary>5v5 timelines for the extractor tests: SteamIDs 1–5 are team A, 6–10 team B.</summary>
public static class RoundTimelineFactory
{
	public static readonly long[] TeamA = [1, 2, 3, 4, 5];
	public static readonly long[] TeamB = [6, 7, 8, 9, 10];

	/// <summary>A round of 100 seconds after freeze end.</summary>
	public static DemoTimelineRound Round(int number = 2, MapSide? winner = MapSide.T, bool teamAOnT = true, float? plant = null) => new(
		number, 0f, 15f, 115f, winner, DemoRoundEndReason.Elimination,
		teamAOnT ? TeamA : TeamB,
		teamAOnT ? TeamB : TeamA,
		plant is { } second ? new DemoBombEvent(second, 1, "p1", 7, null) : null,
		null);

	/// <summary>Team A carries 4000 with helmets, team B 3000 with defusers, whatever side they are on.</summary>
	public static DemoRoundEconomy Economy(int number = 2, bool teamAOnT = true) => new(number,
	[
		.. TeamA.Select(id => Player(id, teamAOnT ? MapSide.T : MapSide.CT, 4000, helmet: true, defuser: false)),
		.. TeamB.Select(id => Player(id, teamAOnT ? MapSide.CT : MapSide.T, 3000, helmet: false, defuser: true))
	]);

	public static DemoKill Kill(long victim, float second, int round = 2) => new(
		round, second, null, new DemoKillParticipant(victim, $"p{victim}", null, null), null,
		"ak47", false, false, false, false, false, false, false, false);

	public static DemoPlayerTrack Track(long steamId, int startSecond, IReadOnlyList<int> health, int round = 2) =>
		new(round, steamId, MapSide.T, startSecond, new int[health.Count * 3], null, health, []);

	public static DemoTimeline Timeline(
		IReadOnlyList<DemoTimelineRound>? rounds = null,
		IReadOnlyList<DemoRoundEconomy>? economy = null,
		IReadOnlyList<DemoKill>? kills = null,
		IReadOnlyList<DemoPlayerTrack>? tracks = null)
	{
		rounds ??= [Round()];
		return new DemoTimeline("de_mirage", MapName.Mirage, true, null, rounds, [])
		{
			Economy = economy ?? rounds.Select(r => Economy(r.Number, r.TerroristSteamIds.Contains(1))).ToList(),
			Kills = kills ?? [],
			Positions = tracks ?? rounds.SelectMany(r => TeamA.Concat(TeamB).Select(id => Track(id, 0, [100], r.Number))).ToList()
		};
	}

	private static DemoPlayerEconomy Player(long id, MapSide side, int equipment, bool helmet, bool defuser) =>
		new(id, $"p{id}", side, equipment, 0, 0, 100, helmet, defuser, null);
}
