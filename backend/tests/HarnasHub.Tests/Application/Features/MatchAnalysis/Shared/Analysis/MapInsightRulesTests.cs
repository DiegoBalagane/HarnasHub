#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared.Analysis;

public class MapInsightRulesTests
{
	#region Public Methods

	[Fact]
	public void Should_return_nothing_without_analysed_matches()
	{
		Assert.Empty(Build(Data(matches: 0)));
	}

	[Fact]
	public void Should_show_the_side_balance_as_a_plain_fact()
	{
		var result = Build(Data(t: new WinRateDto(2, 10), ct: new WinRateDto(9, 10)));

		var insight = Assert.Single(result, i => i.Code == "side-imbalance");
		Assert.Equal((InsightTone.Neutral, "Strony: T 2 z 10, CT 9 z 10"), (insight.Tone, insight.Title));
	}

	[Fact]
	public void Should_name_opening_zones_without_a_tone()
	{
		var result = Build(Data(openings:
		[
			new MapOpeningZoneDto("T", "A Site", 7, 2),
			new MapOpeningZoneDto("CT", "Mid", 1, 5)
		]));

		Assert.Contains(result, i => i.Code == "opening-best" && i.Tone == InsightTone.Neutral);
		Assert.Contains(result, i => i.Code == "opening-worst" && i.Tone == InsightTone.Neutral);
	}

	[Fact]
	public void Should_show_the_pro_site_split_next_to_ours()
	{
		var pro = ProReferences.Of(ProReferences.Row(TeamMeasures.PlantSite, MapSide.T, 0.6));

		var result = Build(Data(sites: [new SiteStatDto("A", 3, 6), new SiteStatDto("B", 1, 2)]), pro);

		var insight = Assert.Single(result, i => i.Code == "site-preference");
		Assert.Equal(InsightTone.Neutral, insight.Tone);
		Assert.Contains("U pro na A trafia 60% bomb.", insight.Detail);
	}

	[Fact]
	public void Should_stay_silent_below_the_minimum_sample()
	{
		var result = Build(Data(t: new WinRateDto(0, 3), ct: new WinRateDto(3, 3)));

		Assert.DoesNotContain(result, i => i.Code == "side-imbalance");
	}

	#endregion

	#region Private Methods

	private static IReadOnlyList<MatchInsightDto> Build(MapAnalyticsDto data, ProReference? pro = null) =>
		MapInsightRules.Build(data, [], pro ?? ProReference.Empty);

	private static MapAnalyticsDto Data(
		int matches = 3,
		WinRateDto? t = null,
		WinRateDto? ct = null,
		IReadOnlyList<MapOpeningZoneDto>? openings = null,
		IReadOnlyList<SiteStatDto>? sites = null) => new(
		"Mirage", true, matches, 0, 20,
		t ?? new WinRateDto(5, 10), ct ?? new WinRateDto(5, 10), new WinRateDto(1, 2),
		[], sites ?? [], [], openings ?? [], new MapTradesDto(0, 0, 0), [], []);

	#endregion
}
