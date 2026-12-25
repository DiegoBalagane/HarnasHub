#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>Keeps <c>ProBenchmarks</c> in step with the stored pro demos and roles.</summary>
public static class ProBenchmarkStore
{
	#region Private Fields

	private static readonly SemaphoreSlim Gate = new(1, 1);

	#endregion

	#region Public Methods

	/// <summary>Held from the recalculation until <c>SaveChanges</c>, so two changes can't overwrite each other's values.</summary>
	public static async Task<IDisposable> LockAsync(CancellationToken cancellationToken)
	{
		await Gate.WaitAsync(cancellationToken);
		return new Releaser();
	}

	/// <summary>The roles as stored.</summary>
	public static async Task<RoleMap> LoadRolesAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken)
	{
		var roles = await dbContext.ProPlayerRoles.AsNoTracking().ToListAsync(cancellationToken);
		return RoleMap.FromEntries(roles.Select(r => (r.PlayerKey, r.Scope, r.Role)));
	}

	/// <summary>Replaces the values with those of the saved demos plus the pending change; the caller holds
	/// <see cref="LockAsync"/> and saves.</summary>
	/// <param name="added">Metrics of a demo about to be saved.</param>
	/// <param name="removedDemoId">A demo about to be deleted.</param>
	/// <param name="roles">Roles about to be saved; null reads the stored ones.</param>
	public static async Task RecalculateAsync(
		IApplicationDbContext dbContext,
		CancellationToken cancellationToken,
		MatchPlayerMetrics? added = null,
		Guid? removedDemoId = null,
		RoleMap? roles = null)
	{
		var stored = await dbContext.TrainingDemos.AsNoTracking()
			.Where(d => d.PlayerMetricsJson != null && d.Id != removedDemoId)
			.Select(d => new { d.MapName, d.PlayerMetricsJson })
			.ToListAsync(cancellationToken);
		var matches = stored.Select(d => ProMetricsJson.Deserialize(d.MapName, d.PlayerMetricsJson!)).ToList();
		if (added is not null)
		{
			matches.Add(added);
		}

		roles ??= await LoadRolesAsync(dbContext, cancellationToken);
		var rows = BenchmarkAggregator.Aggregate(matches, roles, BenchmarkRow.DefaultMinimumPlayers);

		dbContext.ProBenchmarks.RemoveRange(await dbContext.ProBenchmarks.ToListAsync(cancellationToken));
		dbContext.ProBenchmarks.AddRange(rows.Select(r => new ProBenchmark
		{
			Id = Guid.NewGuid(),
			MapName = r.Map,
			Side = r.Side,
			Role = r.Role,
			MetricId = (int)r.Metric,
			Variant = r.Variant ?? string.Empty,
			Median = r.Median,
			Percentile25 = r.Percentile25,
			Percentile75 = r.Percentile75,
			Players = r.Players,
			PlayersSeen = r.PlayersSeen,
			Samples = r.Samples
		}));
	}

	#endregion

	#region Private Types

	private sealed class Releaser : IDisposable
	{
		private bool _released;

		public void Dispose()
		{
			if (!_released)
			{
				_released = true;
				Gate.Release();
			}
		}
	}

	#endregion
}
