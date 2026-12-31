#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>One comparison with what it was made from.</summary>
public record TeamComparison(ProTeamComparison Dto, OurTeamValue Ours, ProTeamBenchmark? Pro);

/// <summary>Puts our team's cases next to the pro values.</summary>
public static class TeamComparisonBuilder
{
	#region Private Fields

	private const double Tolerance = 1e-9;

	#endregion

	#region Public Methods

	/// <summary>One comparison per measure, side and variant we have cases of, in the order of
	/// <see cref="TeamMeasures.All"/>. Round numbers are kept only for a single match, where they mean something.</summary>
	public static IReadOnlyList<TeamComparison> Build(
		IReadOnlyCollection<TeamStatEvent> events, ProReference pro, ComparisonScope scope)
	{
		var order = TeamMeasures.All.Select((m, i) => (m.Code, Index: i)).ToDictionary(x => x.Code, x => x.Index);

		return events
			.GroupBy(e => (e.Measure, e.Side, Variant: TeamMeasures.Find(e.Measure)!.Kind == TeamMeasureKind.Setup ? "" : e.Variant))
			.OrderBy(g => order[g.Key.Measure]).ThenBy(g => g.Key.Side).ThenByDescending(g => g.Key.Variant, StringComparer.Ordinal)
			.Select(g => Compare(Value(TeamMeasures.Find(g.Key.Measure)!, g.Key.Variant, g.ToList()), g.ToList(), pro, scope))
			.ToList();
	}

	#endregion

	#region Private Methods

	private static OurTeamValue Value(TeamMeasure measure, string variant, List<TeamStatEvent> events)
	{
		var side = events[0].Side;
		if (measure.Kind == TeamMeasureKind.Setup)
		{
			var most = events.GroupBy(e => e.Variant)
				.OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
				.First();

			return new OurTeamValue(measure, side, variant, most.Count(), events.Count, (double)most.Count() / events.Count, most.Key);
		}

		if (measure.Kind == TeamMeasureKind.Share)
		{
			var count = (int)events.Sum(e => e.Value);
			return new OurTeamValue(measure, side, variant, count, events.Count, (double)count / events.Count, "");
		}

		var median = TeamBenchmarkAggregator.Median(events.Select(e => e.Value).ToList());
		return new OurTeamValue(measure, side, variant, 0, events.Count, median, "");
	}

	private static TeamComparison Compare(OurTeamValue ours, List<TeamStatEvent> events, ProReference reference, ComparisonScope scope)
	{
		var measure = ours.Measure;
		var row = reference.Find(measure.Code, ours.Side, ours.Variant).FirstOrDefault();
		var verdict = Verdict(ours, row, scope);
		var variant = ours.Variant.Length == 0 ? "" : $"-{ours.Variant}";

		var dto = new ProTeamComparison(
			$"{measure.Code}{variant}-{ours.Side.ToString().ToLowerInvariant()}",
			ProInsightTexts.Title(measure, ours.Side, ours.Variant),
			ours.Side,
			Unit(measure.Kind),
			verdict,
			ProInsightTexts.OurText(ours),
			row is null ? null : ProInsightTexts.ProText(measure, row),
			ProInsightTexts.Action(measure, verdict, ours.Value, row?.Value),
			ours.Value,
			row?.Value,
			row?.Low,
			row?.High,
			row?.Demos ?? 0,
			row is { MapName: null },
			row?.SmallSample ?? false,
			scope == ComparisonScope.Match ? Rounds(measure, verdict, events) : []);

		return new TeamComparison(dto, ours, row);
	}

	private static ProVerdict Verdict(OurTeamValue ours, ProTeamBenchmark? row, ComparisonScope scope)
	{
		var measure = ours.Measure;
		if (row is null)
		{
			return ProVerdict.NoReference;
		}

		if ((scope == ComparisonScope.Match && !measure.RatedInMatch) || ours.Sample < measure.MinimumSample)
		{
			return ProVerdict.TooFewRounds;
		}

		if (measure.Direction != TeamMeasureDirection.Neutral)
		{
			return ProVerdictRules.Judge(ours.Count, ours.Sample, row.Numerator, row.Samples, measure.Direction, scope);
		}

		var different = measure.Kind == TeamMeasureKind.Setup
			? row.Variant != ours.Setup
			: row.Low is { } low && row.High is { } high && (ours.Value < low - Tolerance || ours.Value > high + Tolerance);

		return different ? ProVerdict.Different : ProVerdict.NoClearDifference;
	}

	// Behind "worse" the rounds where it went wrong, behind "better" the ones where it went right, else all of them.
	private static List<int> Rounds(TeamMeasure measure, ProVerdict verdict, List<TeamStatEvent> events)
	{
		var backing = events.AsEnumerable();
		if (verdict is ProVerdict.Better or ProVerdict.Worse)
		{
			var good = measure.Direction == TeamMeasureDirection.LessIsBetter ? 0d : 1d;
			backing = events.Where(e => e.Value == good == (verdict == ProVerdict.Better));
		}

		return backing.Select(e => e.RoundNumber).Distinct().Order().ToList();
	}

	private static ProUnit Unit(TeamMeasureKind kind) => kind switch
	{
		TeamMeasureKind.Seconds => ProUnit.Seconds,
		TeamMeasureKind.Count => ProUnit.Count,
		TeamMeasureKind.Setup => ProUnit.Setup,
		_ => ProUnit.Share
	};

	#endregion
}
