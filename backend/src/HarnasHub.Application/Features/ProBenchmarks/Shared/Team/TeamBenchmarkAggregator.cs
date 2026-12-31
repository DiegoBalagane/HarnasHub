#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>The stored measures of one demo with what is needed to group them.</summary>
public record DemoTeamStats(MapName? Map, Guid DemoId, string SeriesKey, IReadOnlyList<TeamStat> Stats);

/// <summary>Turns the team measures of many demos into reference values per map and over all maps. One team on one side
/// in one demo is one observation. A group without enough demos, series or cases gets no row.</summary>
public static class TeamBenchmarkAggregator
{
	#region Public Fields

	/// <summary>Demos from which a value is a full one.</summary>
	public const int FullDemos = 10;

	/// <summary>Fewest demos that give a value at all.</summary>
	public const int SmallDemos = 5;

	/// <summary>Fewest different series behind a value, so that one team's habits are not "what pros do".</summary>
	public const int MinimumSeries = 3;

	/// <summary>Fewest cases behind a value (an estimate).</summary>
	public const int MinimumSamples = 30;

	/// <summary>Fewest observations a range of values is given for.</summary>
	public const int RangeObservations = 8;

	#endregion

	#region Public Methods

	/// <summary>The rows of the reference table, without ids.</summary>
	public static IReadOnlyList<ProTeamBenchmark> Aggregate(IReadOnlyCollection<DemoTeamStats> demos)
	{
		var observations = demos
			.SelectMany(d => d.Stats.Select(s => new Observation(d.Map, d.DemoId, d.SeriesKey, s)))
			.Where(o => TeamMeasures.Find(o.Stat.Measure) is not null)
			.ToList();
		// A setup on one map says nothing about another, so it has no value over all maps.
		var overall = observations.Where(o => TeamMeasures.Find(o.Stat.Measure)!.Kind != TeamMeasureKind.Setup)
			.Select(o => o with { Map = null });

		return observations.Where(o => o.Map is not null)
			.Concat(overall)
			// The variant of a setup is its value, not a group of its own.
			.GroupBy(o => (o.Map, o.Stat.Side, o.Stat.Measure, Variant: IsSetup(o.Stat) ? string.Empty : o.Stat.Variant))
			.OrderBy(g => g.Key.Map).ThenBy(g => g.Key.Side)
			.ThenBy(g => g.Key.Measure, StringComparer.Ordinal).ThenBy(g => g.Key.Variant, StringComparer.Ordinal)
			.SelectMany(g => Rows(g.Key.Map, g.Key.Side, TeamMeasures.Find(g.Key.Measure)!, g.Key.Variant, g.ToList()))
			.ToList();
	}

	#endregion

	#region Private Methods

	private static bool IsSetup(TeamStat stat) => TeamMeasures.Find(stat.Measure)!.Kind == TeamMeasureKind.Setup;

	private static IEnumerable<ProTeamBenchmark> Rows(
		MapName? map, MapSide side, TeamMeasure measure, string variant, List<Observation> group)
	{
		var demos = group.Select(o => o.DemoId).Distinct().Count();
		var series = group.Select(o => o.SeriesKey).Distinct(StringComparer.Ordinal).Count();
		var samples = group.Sum(o => o.Stat.Samples);
		if (demos < SmallDemos || series < MinimumSeries || samples < MinimumSamples)
		{
			yield break;
		}

		var row = () => new ProTeamBenchmark
		{
			MapName = map,
			Side = side,
			Measure = measure.Code,
			Variant = variant,
			Demos = demos,
			Series = series,
			Observations = group.Select(o => (o.DemoId, o.Stat.Team)).Distinct().Count(),
			Samples = samples,
			SmallSample = demos < FullDemos
		};

		if (measure.Kind == TeamMeasureKind.Setup)
		{
			foreach (var setup in group.GroupBy(o => o.Stat.Variant).OrderBy(g => g.Key, StringComparer.Ordinal))
			{
				var item = row();
				item.Variant = setup.Key;
				item.Numerator = setup.Sum(o => o.Stat.Numerator);
				item.Value = (double)item.Numerator / samples;
				yield return item;
			}

			yield break;
		}

		var numbers = measure.Kind is TeamMeasureKind.Seconds or TeamMeasureKind.Count;
		double Value(Observation o) => numbers
			? Median(o.Stat.Values ?? [])
			: (double)o.Stat.Numerator / o.Stat.Samples;

		var result = row();
		result.Numerator = group.Sum(o => o.Stat.Numerator);
		result.Value = numbers ? Median(group.Select(Value).ToList()) : (double)result.Numerator / samples;

		var ranged = group.Where(o => o.Stat.Samples >= measure.MinimumSample).Select(Value).Order().ToList();
		if (ranged.Count >= RangeObservations)
		{
			result.Low = BenchmarkAggregator.Quantile(ranged, 0.25);
			result.High = BenchmarkAggregator.Quantile(ranged, 0.75);
		}

		yield return result;
	}

	/// <summary>The middle value, 0 for none.</summary>
	internal static double Median(IReadOnlyList<double> values) =>
		values.Count == 0 ? 0d : BenchmarkAggregator.Quantile(values.Order().ToList(), 0.5);

	#endregion

	#region Private Types

	private sealed record Observation(MapName? Map, Guid DemoId, string SeriesKey, TeamStat Stat);

	#endregion
}
