#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

/// <summary>Which pro values a map is compared with.</summary>
public enum ProStatusKind
{
	None = 0,
	AllMaps = 1,
	Map = 2
}

/// <summary><paramref name="MapDemos"/> pro demos of the map, <paramref name="DemosNeeded"/> more until it has a full set.</summary>
public record ProStatusDto(ProStatusKind Status, int MapDemos, int DemosNeeded);

/// <summary>The pro values one map is compared with. Everything that runs the rules loads it the same way, so a rated
/// insight is found again.</summary>
public record ProReference(MapName? Map, IReadOnlyList<ProTeamBenchmark> Rows, int MapDemos)
{
	#region Public Fields

	/// <summary>No pro demos at all.</summary>
	public static ProReference Empty { get; } = new(null, [], 0);

	#endregion

	#region Public Properties

	/// <summary>What the values come from.</summary>
	public ProStatusDto Status => new(
		Rows.Count == 0 ? ProStatusKind.None
			: Rows.Any(r => r.MapName is not null && !r.SmallSample) || Rows.All(r => r.MapName is not null) ? ProStatusKind.Map
			: ProStatusKind.AllMaps,
		MapDemos,
		Math.Max(0, TeamBenchmarkAggregator.FullDemos - MapDemos));

	#endregion

	#region Public Methods

	/// <summary>The rows of the best level that has this measure, empty when none has. For a setup these are all of its
	/// setups; for anything else one row.</summary>
	public IReadOnlyList<ProTeamBenchmark> Find(string measure, MapSide side, string variant = "")
	{
		var setup = TeamMeasures.Find(measure)?.Kind == TeamMeasureKind.Setup;

		return Rows
			.Where(r => r.Measure == measure && r.Side == side && (setup || r.Variant == variant)
				&& (r.MapName is null || r.MapName == Map))
			.GroupBy(Preference)
			.OrderBy(g => g.Key)
			.FirstOrDefault()
			?.OrderByDescending(r => r.Numerator).ThenBy(r => r.Variant, StringComparer.Ordinal).ToList() ?? [];
	}

	#endregion

	#region Private Methods

	// A full sample beats a small one. The map comes first among full samples; among small ones all maps do, because one
	// map's sample is far thinner.
	private static int Preference(ProTeamBenchmark row) => (row.SmallSample, AllMaps: row.MapName is null) switch
	{
		(false, false) => 0,
		(false, true) => 1,
		(true, true) => 2,
		(true, false) => 3
	};

	#endregion
}

/// <summary>Keeps <c>ProTeamBenchmarks</c> in step with the stored pro demos.</summary>
public static class TeamBenchmarkStore
{
	#region Public Methods

	/// <summary>The values <paramref name="map"/> is compared with; reads only the ready rows, never a timeline.</summary>
	public static async Task<ProReference> LoadAsync(
		IApplicationDbContext dbContext, MapName? map, CancellationToken cancellationToken)
	{
		var rows = await dbContext.ProTeamBenchmarks.AsNoTracking()
			.Where(b => b.MapName == null || b.MapName == map)
			.ToListAsync(cancellationToken);
		var mapDemos = map is null
			? 0
			: await dbContext.TrainingDemos.CountAsync(d => d.MapName == map && d.TeamStatsJson != null, cancellationToken);

		return new ProReference(map, rows, mapDemos);
	}

	/// <summary>Replaces the values with those of the saved demos plus the pending change; the caller holds
	/// <see cref="IProBenchmarkLock"/>, saves and commits.</summary>
	/// <param name="added">A demo about to be saved.</param>
	/// <param name="removedDemoId">A demo about to be deleted.</param>
	public static async Task RecalculateAsync(
		IApplicationDbContext dbContext,
		CancellationToken cancellationToken,
		TrainingDemo? added = null,
		Guid? removedDemoId = null)
	{
		var stored = await dbContext.TrainingDemos.AsNoTracking()
			.Where(d => d.TeamStatsJson != null && d.Id != removedDemoId)
			.Select(d => new { d.MapName, d.Id, d.SeriesKey, d.TeamStatsJson })
			.ToListAsync(cancellationToken);
		var demos = stored
			.Select(d => new DemoTeamStats(d.MapName, d.Id, d.SeriesKey, TeamStatsJson.Deserialize(d.TeamStatsJson!)))
			.ToList();
		if (added?.TeamStatsJson is { } json)
		{
			demos.Add(new DemoTeamStats(added.MapName, added.Id, added.SeriesKey, TeamStatsJson.Deserialize(json)));
		}

		var rows = TeamBenchmarkAggregator.Aggregate(demos);
		foreach (var row in rows)
		{
			row.Id = Guid.NewGuid();
		}

		dbContext.ProTeamBenchmarks.RemoveRange(await dbContext.ProTeamBenchmarks.ToListAsync(cancellationToken));
		dbContext.ProTeamBenchmarks.AddRange(rows);
	}

	#endregion
}
