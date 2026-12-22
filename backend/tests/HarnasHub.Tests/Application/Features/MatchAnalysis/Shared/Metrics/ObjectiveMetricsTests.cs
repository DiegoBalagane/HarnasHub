#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics.MetricTestSupport;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Metrics 8, 10 and 11.</summary>
public class ObjectiveMetricsTests
{
	#region Public Methods

	[Theory]
	[InlineData(true, 20f, 1)]
	[InlineData(false, 20f, 1)]
	[InlineData(true, 21f, 0)]
	public void Death_soon_after_gaining_the_advantage_counts(bool onT, float diedAt, int died)
	{
		var result = Calculate(Timeline(onT, [Kill(1, 3, 10, onT), Kill(4, 1, diedAt, onT)]));

		AssertCounts(Metric(result, 1, PlayerMetricId.DeathsAfterAdvantage, Ours(onT)), died, 1);
		AssertCounts(Metric(result, 2, PlayerMetricId.DeathsAfterAdvantage, Ours(onT)), 0, 1);
	}

	[Theory]
	[InlineData(true, PlayerMetricId.PostPlant, MapSide.T)]
	[InlineData(false, PlayerMetricId.Retake, MapSide.CT)]
	public void Rounds_alive_at_the_plant_count_for_their_side(bool onT, PlayerMetricId id, MapSide winner)
	{
		var timeline = Timeline(onT, [Kill(3, 2, 10, onT)]) with
		{
			Rounds = [MatchTimelineFactory.Round(1, winner, onT, plantSite: DemoBombSite.A)]
		};

		var result = Calculate(timeline);

		AssertCounts(Metric(result, 1, id, Ours(onT)), 1, 1);
		AssertCounts(Metric(result, 2, id, Ours(onT)), 0, 0);
	}

	[Fact]
	public void Round_without_a_plant_adds_no_sample()
	{
		var result = Calculate(Timeline(true, [Kill(1, 3, 10, true)]));

		AssertCounts(Metric(result, 1, PlayerMetricId.PostPlant, MapSide.T), 0, 0);
	}

	#endregion
}
