#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Pure, deterministic computation of every per-player metric of our players in one match.</summary>
public static class PlayerMetricCalculator
{
	#region Private Fields

	private static readonly string?[] ClutchVariants = ["1v1", "1v2", "1v3+"];

	#endregion

	#region Public Methods

	/// <summary>Computes the metrics of <paramref name="context"/>; <paramref name="library"/> is the team's pinned nades
	/// on the match's map. Returns no players when our team is unresolved, so opponents are never profiled.</summary>
	public static MatchPlayerMetrics Calculate(AnalysisContext context, IReadOnlyList<LibraryNade> library)
	{
		var timeline = context.Timeline;
		if (!context.Resolved)
		{
			return new MatchPlayerMetrics(timeline.MapName, []);
		}

		var kills = timeline.Kills.ToLookup(k => k.RoundNumber);
		var tracks = timeline.Positions.ToLookup(t => t.RoundNumber);
		var rounds = timeline.Rounds
			.OrderBy(r => r.Number)
			.Select(r => new RoundFacts(context, r, kills[r.Number], tracks[r.Number]))
			.ToList();

		var tally = new MetricTally();
		Register(tally, timeline, library, rounds);

		foreach (var round in rounds)
		{
			CombatMetrics.Apply(tally, round);
			PositionMetrics.Apply(tally, round, timeline.MapName);
			ObjectiveMetrics.Apply(tally, round);
		}

		CombatMetrics.ApplyClutches(tally, context, rounds);
		UtilityMetrics.Apply(tally, timeline, library, rounds);
		EconomyMetrics.Apply(tally, timeline, rounds);

		var players = rounds.SelectMany(r => r.Ours).Distinct().Order()
			.Select(id => new PlayerMetrics(id, context.Name(id), tally.For(id)))
			.ToList();

		return new MatchPlayerMetrics(timeline.MapName, players);
	}

	#endregion

	#region Private Methods

	// Decides which metrics this timeline can answer at all; the rest are reported as not collected, never as zero.
	private static void Register(MetricTally tally, DemoTimeline timeline, IReadOnlyList<LibraryNade> library, List<RoundFacts> rounds)
	{
		var hasKills = timeline.Kills.Count > 0;
		var hasPositions = hasKills && timeline.Positions.Count > 0;
		var aligned = timeline.MapName is { } map && MapZones.HasZones(map);
		var hasFlashes = timeline.Blinds.Count > 0 && timeline.Grenades.Count > 0;
		var hasDetonations = hasFlashes && timeline.Grenades.Any(g => g.Type == DemoGrenadeType.Flash && g.DetonationSecond is not null);
		var hasEconomy = hasKills && timeline.Economy.Count > 0;

		foreach (var id in Enum.GetValues<PlayerMetricId>())
		{
			var collected = id switch
			{
				PlayerMetricId.TradeOpportunitiesUsed or PlayerMetricId.IsolatedDeaths => hasPositions,
				PlayerMetricId.RepeatedDeathZone => hasKills && aligned,
				PlayerMetricId.EnemiesPerFlash or PlayerMetricId.TeamBlindsPerFlash => hasFlashes,
				PlayerMetricId.FlashToKill => hasKills && hasDetonations,
				// Library pins are radar-image coordinates, so they only compare on maps whose positions line up with it.
				PlayerMetricId.LibraryGrenades => aligned && library.Count > 0,
				PlayerMetricId.FullBuyDifferential or PlayerMetricId.AwpDifferential => hasEconomy,
				PlayerMetricId.Adr => timeline.Damage.Count > 0,
				PlayerMetricId.UnusedGrenadeValue => timeline.Kills.Any(k => k.VictimGrenades is not null),
				_ => hasKills
			};

			var variants = id switch
			{
				PlayerMetricId.Clutches => ClutchVariants,
				PlayerMetricId.RepeatedDeathZone or PlayerMetricId.LibraryGrenades => [timeline.MapName?.ToString()],
				_ => [null]
			};

			foreach (var round in rounds)
			{
				foreach (var player in round.Ours)
				{
					foreach (var variant in variants)
					{
						tally.Register(player, round.Side(player), id, variant, collected);
					}
				}
			}
		}
	}

	#endregion
}
