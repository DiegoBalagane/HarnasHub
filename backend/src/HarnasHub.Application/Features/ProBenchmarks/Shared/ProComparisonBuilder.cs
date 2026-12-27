#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>One match value of our team next to the pro players' median and middle half. <paramref name="AllMaps"/> says
/// the pro numbers come from all maps, <paramref name="SmallSample"/> that they come from the small sample level.</summary>
public record ProComparisonDto(
	PlayerMetricId Metric,
	MapSide Side,
	string? Variant,
	int OurNumerator,
	int OurSample,
	double OurValue,
	double ProMedian,
	double ProPercentile25,
	double ProPercentile75,
	int ProPlayers,
	int ProSamples,
	bool AllMaps,
	bool SmallSample);

/// <summary>Compares our team's shares in one match with the pro reference values. No verdicts: one match
/// is too small a sample for them.</summary>
public static class ProComparisonBuilder
{
	#region Public Fields

	/// <summary>Most events our team needs in the match, whatever a single player's minimum is (an estimate: a team plays
	/// about 60 rounds per side in a match).</summary>
	public const int MaxTeamSample = 40;

	#endregion

	#region Public Methods

	/// <summary><paramref name="ours"/> are the stored metrics of our players in one match on <paramref name="map"/>.</summary>
	public static IReadOnlyList<ProComparisonDto> Build(
		MapName? map, IReadOnlyCollection<PlayerMatchMetric> ours, IReadOnlyCollection<ProBenchmark> values)
	{
		var reference = values.Where(v => v.Median is not null)
			.ToLookup(v => (v.Side, v.MetricId, v.Variant));

		return ours
			.Where(m => m.Collected && IsShare((PlayerMetricId)m.MetricId))
			.GroupBy(m => (m.Side, m.MetricId, m.Variant))
			.OrderBy(g => g.Key.Side).ThenBy(g => g.Key.MetricId).ThenBy(g => g.Key.Variant, StringComparer.Ordinal)
			.Select(g => Compare(g.Key.Side, (PlayerMetricId)g.Key.MetricId, g.Key.Variant,
				g.Sum(m => m.Numerator), g.Sum(m => m.SampleSize), reference[g.Key], map))
			.OfType<ProComparisonDto>()
			.ToList();
	}

	#endregion

	#region Private Methods

	// Metrics 12 and 16 are shares too, but their variant is the map.
	private static bool IsShare(PlayerMetricId id) =>
		MetricTrend.IsComparable(id) && id is not (PlayerMetricId.RepeatedDeathZone or PlayerMetricId.LibraryGrenades);

	private static ProComparisonDto? Compare(
		MapSide side, PlayerMetricId id, string variant, int numerator, int sample, IEnumerable<ProBenchmark> reference, MapName? map)
	{
		if (sample < Math.Min(PlayerMetricRules.MinimumSample(id), MaxTeamSample))
		{
			return null;
		}

		var pro = reference
			.Where(r => r.MapName is null || r.MapName == map)
			.OrderBy(Preference)
			.FirstOrDefault();
		if (pro is null)
		{
			return null;
		}

		return new ProComparisonDto(
			id, side, variant.Length == 0 ? null : variant, numerator, sample, (double)numerator / sample,
			pro.Median!.Value, pro.Percentile25!.Value, pro.Percentile75!.Value, pro.Players, pro.Samples,
			pro.MapName is null, pro.SmallSample);
	}

	// A full sample beats a small one. The map comes first among full samples; among small ones all maps do, because one
	// map's sample is far thinner.
	private static int Preference(ProBenchmark row) => (row.SmallSample, AllMaps: row.MapName is null) switch
	{
		(false, false) => 0,
		(false, true) => 1,
		(true, true) => 2,
		(true, false) => 3
	};

	#endregion
}
