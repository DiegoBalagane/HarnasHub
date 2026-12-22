#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Builders for the metric tests; team A (1, 2) is ours, team B (3, 4) is the enemy.</summary>
internal static class MetricTestSupport
{
	#region Internal Methods

	internal static MapSide Ours(bool teamAOnT) => teamAOnT ? MapSide.T : MapSide.CT;

	internal static DemoKill Kill(long killer, long victim, float seconds, bool teamAOnT, bool opening = false, DemoPosition? at = null, int round = 1) =>
		MatchTimelineFactory.Kill(round, killer, victim, opening, teamAOnT, seconds, at);

	internal static DemoPosition At(float x, float z = 0, float radarX = 0.5f, float radarY = 0.5f) => new(x, 0, z, radarX, radarY);

	/// <summary>A player standing still at <paramref name="x"/> for the first 60 seconds of a round.</summary>
	internal static DemoPlayerTrack Track(long player, float x, int round = 1) => new(
		round, player, MapSide.T, 0,
		Enumerable.Range(0, 60).SelectMany(_ => new[] { (int)x, 0, 0 }).ToList(),
		null,
		Enumerable.Repeat(100, 60).ToList(),
		Enumerable.Repeat("ak47", 60).ToList());

	internal static DemoBlind Blind(long attacker, long victim, float seconds, float duration = 2f, bool teamFlash = false) => new(
		1, seconds,
		new DemoKillParticipant(attacker, $"p{attacker}", null, null),
		new DemoKillParticipant(victim, $"p{victim}", null, null),
		duration, teamFlash);

	internal static DemoGrenade Flash(int id, float detonation, long thrower = 1) =>
		DemoTimelineFactory.Grenade(id, 1, DemoGrenadeType.Flash) with { ThrowerSteamId64 = thrower, DetonationSecond = detonation };

	internal static DemoTimeline Timeline(
		bool teamAOnT,
		IReadOnlyList<DemoKill> kills,
		IReadOnlyList<DemoGrenade>? grenades = null,
		MapSide? winner = MapSide.T) =>
		DemoTimelineFactory.Timeline([DemoTimelineFactory.Round(1, winner, teamAOnT)], grenades ?? []) with
		{
			Kills = kills,
			// Loadouts of a round that doesn't exist: proof everyone took part (RoundParticipants) without feeding a metric.
			Economy = [MatchTimelineFactory.Economy(99, 800, 800)]
		};

	internal static MatchPlayerMetrics Calculate(DemoTimeline timeline, IReadOnlyList<LibraryNade>? library = null) =>
		PlayerMetricCalculator.Calculate(AnalysisContext.Create(timeline, DemoTimelineFactory.TeamA), library ?? []);

	internal static PlayerMetric Metric(MatchPlayerMetrics result, long player, PlayerMetricId id, MapSide side, string? variant = null) =>
		result.Players.Single(p => p.SteamId64 == player).Metrics.Single(m => m.Id == id && m.Side == side && m.Variant == variant);

	/// <summary>Asserts counter and sample, and that a sample this small yields no value.</summary>
	internal static void AssertCounts(PlayerMetric metric, int numerator, int sample)
	{
		Assert.Equal((numerator, sample), (metric.Numerator, metric.SampleSize));
		Assert.Equal(PlayerMetricStatus.InsufficientSample, metric.Status);
		Assert.Null(metric.Value);
	}

	#endregion
}
