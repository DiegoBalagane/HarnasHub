#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>One case of a measure in one round. For a share <paramref name="Value"/> is 1 when it happened and 0 when it
/// did not; for seconds and counts it is the number itself; for a setup <paramref name="Variant"/> names it.</summary>
public record TeamStatEvent(string Measure, MapSide Side, string Variant, int RoundNumber, double Value);

/// <summary>Pure team measures of one timeline, the same for pro teams and for us, so the two can be compared.</summary>
public static partial class TeamStatCalculator
{
	#region Public Methods

	/// <summary>Every case the measures find for <paramref name="team"/>. Only rounds with a known winner and a known side
	/// of the team count; bots (SteamID 0) are never part of a team.</summary>
	public static IReadOnlyList<TeamStatEvent> Compute(DemoTimeline timeline, IReadOnlySet<long> team)
	{
		var members = team.Where(id => id != 0).ToList();
		if (members.Count == 0)
		{
			return [];
		}

		var context = AnalysisContext.Create(timeline, members);
		var filtered = context.Timeline;
		var kills = filtered.Kills.ToLookup(k => k.RoundNumber);
		var tracks = filtered.Positions.ToLookup(t => t.RoundNumber);
		var grenades = filtered.Grenades.ToLookup(g => g.RoundNumber);
		var economy = filtered.Economy.ToDictionary(e => e.RoundNumber);
		var winners = filtered.Rounds.ToDictionary(r => r.Number, r => r.WinnerSide);

		var events = new List<TeamStatEvent>();
		foreach (var round in filtered.Rounds.OrderBy(r => r.Number))
		{
			if (round.WinnerSide is not { } winner || context.OurSide(round) is not { } side)
			{
				continue;
			}

			var scope = new RoundScope(
				new RoundFacts(context, round, kills[round.Number], tracks[round.Number]),
				side,
				winner == side,
				grenades[round.Number].ToList(),
				economy.GetValueOrDefault(round.Number),
				events);

			Rounds(scope, filtered, context, winners);
			Combat(scope);
			Positions(scope, filtered);
			Utility(scope, filtered);
		}

		return events;
	}

	/// <summary>The two teams of a demo as they started: the first round's T side, then its CT side.</summary>
	public static (IReadOnlySet<long> First, IReadOnlySet<long> Second) Teams(DemoTimeline timeline)
	{
		var first = timeline.Rounds.OrderBy(r => r.Number).FirstOrDefault();
		return (
			(first?.TerroristSteamIds ?? []).Where(id => id != 0).ToHashSet(),
			(first?.CounterTerroristSteamIds ?? []).Where(id => id != 0).ToHashSet());
	}

	#endregion

	#region Private Types

	// One round seen by one team.
	private sealed record RoundScope(
		RoundFacts Facts,
		MapSide Side,
		bool Won,
		List<DemoGrenade> Grenades,
		DemoRoundEconomy? Economy,
		List<TeamStatEvent> Events)
	{
		public int Number => Facts.Round.Number;

		public BuyType? Buy => BuyOf(Side);

		public BuyType? OpponentBuy => BuyOf(Side == MapSide.T ? MapSide.CT : MapSide.T);

		public void Add(string measure, double value, string variant = "") =>
			Events.Add(new TeamStatEvent(measure, Side, variant, Number, value));

		public void Add(string measure, bool happened, string variant = "") => Add(measure, happened ? 1d : 0d, variant);

		// A player of this team on this round's side.
		public bool IsMember(long steamId64) => Facts.Played(steamId64) && Facts.Side(steamId64) == Side && Facts.Ours.Contains(steamId64);

		private BuyType? BuyOf(MapSide side)
		{
			var players = Economy?.Players.Where(p => p.Side == side).ToList();
			return players is null || players.Count == 0
				? null
				: BuyTypeClassifier.Classify(Number, players.Sum(p => p.EquipmentValue), players.Count);
		}
	}

	#endregion
}
