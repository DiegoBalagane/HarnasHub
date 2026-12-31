#region Usings

using System.Text.Json;
using System.Text.Json.Serialization;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>What one team of a demo did on one side in one measure. <paramref name="Numerator"/> out of
/// <paramref name="Samples"/> for a share or a setup, <paramref name="Values"/> (one per round) for seconds and counts.</summary>
public record TeamStat(
	int Team,
	MapSide Side,
	string Measure,
	string Variant,
	int Numerator,
	int Samples,
	IReadOnlyList<double>? Values = null);

/// <summary>The stored form of one demo's team measures: no players and no team names, only team 1 and team 2.</summary>
public static class TeamStatsJson
{
	#region Public Fields

	/// <summary>Version of the measures; raise it to have stored demos computed again.</summary>
	public const int Version = 1;

	#endregion

	#region Private Fields

	private static readonly JsonSerializerOptions Options = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	#endregion

	#region Public Methods

	/// <summary>The measures of both teams of <paramref name="timeline"/>.</summary>
	public static IReadOnlyList<TeamStat> Collect(DemoTimeline timeline)
	{
		var (first, second) = TeamStatCalculator.Teams(timeline);

		return Sum(1, TeamStatCalculator.Compute(timeline, first))
			.Concat(Sum(2, TeamStatCalculator.Compute(timeline, second)))
			.ToList();
	}

	/// <summary><see cref="Collect"/> as stored text.</summary>
	public static string Serialize(DemoTimeline timeline) => JsonSerializer.Serialize(Collect(timeline), Options);

	/// <summary>The measures of one stored demo.</summary>
	public static IReadOnlyList<TeamStat> Deserialize(string json) =>
		JsonSerializer.Deserialize<List<TeamStat>>(json, Options) ?? [];

	#endregion

	#region Private Methods

	private static IEnumerable<TeamStat> Sum(int team, IReadOnlyList<TeamStatEvent> events) =>
		events
			.GroupBy(e => (e.Side, e.Measure, e.Variant))
			.Select(g =>
			{
				var kind = TeamMeasures.Find(g.Key.Measure)!.Kind;
				return kind is TeamMeasureKind.Seconds or TeamMeasureKind.Count
					? new TeamStat(team, g.Key.Side, g.Key.Measure, g.Key.Variant, 0, g.Count(),
						g.Select(e => Math.Round(e.Value, 1)).ToList())
					: new TeamStat(team, g.Key.Side, g.Key.Measure, g.Key.Variant, (int)g.Sum(e => e.Value), g.Count());
			});

	#endregion
}
