#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>Metrics of a pro demo, the same for the admin upload and the local benchmark tool.</summary>
public static class ProDemoMetrics
{
	#region Public Methods

	/// <summary>Metrics of every player on both teams. The calculators work per side, so naming everybody "ours" gives
	/// each player the numbers they would get in their own team's analysis. No nade library exists for other teams.</summary>
	public static MatchPlayerMetrics Calculate(DemoTimeline timeline)
	{
		var everyone = timeline.Rounds
			.SelectMany(r => r.TerroristSteamIds.Concat(r.CounterTerroristSteamIds))
			.ToHashSet();

		return PlayerMetricCalculator.Calculate(AnalysisContext.Create(timeline, everyone), []);
	}

	/// <summary>Why the timeline can't feed the reference values (Polish), or null when it can.</summary>
	public static string? UnusableReason(DemoTimeline timeline)
	{
		if (timeline.MapName is null)
		{
			return $"mapa spoza puli lub nieodczytana ({timeline.RawMapName ?? "brak nazwy"})";
		}

		return timeline.Rounds.Count == 0 || timeline.Kills.Count == 0
			? "brak rund lub zabójstw (demka ucięta, pusta albo sama rozgrzewka)"
			: null;
	}

	#endregion
}
