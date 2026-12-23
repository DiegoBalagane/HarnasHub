#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

// One round prepared for the calculators: who played on which side, its deaths in order and its position tracks.
internal sealed class RoundFacts
{
	#region Private Fields

	private readonly Dictionary<long, MapSide> _sides = [];
	private readonly Dictionary<long, int> _deathIndex = [];
	private readonly ILookup<long, DemoPlayerTrack> _tracks;

	#endregion

	#region Constructors

	public RoundFacts(AnalysisContext context, DemoTimelineRound round, IEnumerable<DemoKill> kills, IEnumerable<DemoPlayerTrack> tracks)
	{
		Round = round;
		Kills = kills.OrderBy(k => k.SecondsIntoRound).ToList();
		EnemyKills = Kills.Where(IsEnemyKill).ToList();
		_tracks = tracks.ToLookup(t => t.SteamId64);

		foreach (var id in round.TerroristSteamIds)
		{
			_sides[id] = MapSide.T;
		}

		foreach (var id in round.CounterTerroristSteamIds)
		{
			_sides[id] = MapSide.CT;
		}

		for (var i = 0; i < Kills.Count; i++)
		{
			_deathIndex.TryAdd(Kills[i].Victim.SteamId64, i);
		}

		// Bots share SteamID 0, so they are never reported.
		Ours = _sides.Keys.Where(id => id != 0 && context.IsOurs(id)).Order().ToList();
	}

	#endregion

	#region Public Properties

	public DemoTimelineRound Round { get; }

	public List<DemoKill> Kills { get; }

	// Kills of an enemy: world deaths and team kills are left out, as in TradeAnalyzer.
	public List<DemoKill> EnemyKills { get; }

	public IReadOnlyList<long> Ours { get; }

	#endregion

	#region Public Methods

	public static bool IsEnemyKill(DemoKill kill) => kill.Killer is not null && !kill.IsTeamKill;

	public MapSide Side(long player) => _sides[player];

	public bool Played(long player) => _sides.ContainsKey(player);

	public IEnumerable<long> Members(MapSide side) => _sides.Where(s => s.Value == side).Select(s => s.Key);

	public DemoKill? DeathOf(long player) => _deathIndex.TryGetValue(player, out var i) ? Kills[i] : null;

	// Still alive when the kill at this position in Kills happened.
	public bool AliveAt(long player, int killIndex) => !_deathIndex.TryGetValue(player, out var i) || i > killIndex;

	public DemoTrackSample? Sample(long player, float secondsIntoRound) =>
		_tracks[player].Select(t => t.At((int)secondsIntoRound)).FirstOrDefault(s => s is not null);

	#endregion
}
