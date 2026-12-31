#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.BackgroundServices;

/// <summary>Runs once per application start: computes team measures from the stored timelines of pro demos that have
/// none yet (or older ones), then recalculates the pro values. Afterwards it does nothing but one query.</summary>
public class TeamStatsBackfillService(
	IServiceScopeFactory scopeFactory, IFileStorage fileStorage, ILogger<TeamStatsBackfillService> logger,
	TimeSpan? retryDelay = null) : BackgroundService
{
	#region Private Fields

	private readonly TimeSpan _retryDelay = retryDelay ?? TimeSpan.FromSeconds(5);

	#endregion

	#region Protected Methods

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		// Without it the host's startup would wait for the whole backfill's synchronous part.
		await Task.Yield();

		if (!fileStorage.IsConfigured)
		{
			return;
		}

		try
		{
			await BackfillAsync(stoppingToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// An unhandled exception here would stop the whole application.
			logger.LogWarning(ex, "Nie udało się uzupełnić miar drużynowych z demek pro");
		}
	}

	#endregion

	#region Private Methods

	private async Task BackfillAsync(CancellationToken cancellationToken)
	{
		List<Guid> pending;
		using (var scope = scopeFactory.CreateScope())
		{
			pending = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().TrainingDemos
				.Where(d => d.TeamStatsVersion == null || d.TeamStatsVersion < TeamStatsJson.Version)
				.Select(d => d.Id)
				.ToListAsync(cancellationToken);
		}

		var computed = 0;
		foreach (var demoId in pending)
		{
			try
			{
				computed += await ComputeAsync(demoId, cancellationToken) ? 1 : 0;
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				// The demo stays pending, so the next start tries again.
				logger.LogWarning(ex, "Nie udało się policzyć miar demki pro {DemoId}", demoId);
			}
		}

		if (computed == 0)
		{
			return;
		}

		logger.LogInformation("Policzono miary drużynowe dla {Count} demek pro", computed);

		for (var attempt = 1; !await TryRecalculateAsync(cancellationToken); attempt++)
		{
			if (attempt == ProBenchmarkRecalculationService.Attempts)
			{
				logger.LogWarning("Nie przeliczono wartości drużynowych pro: wciąż trwa inne przeliczanie");
				return;
			}

			await Task.Delay(_retryDelay, cancellationToken);
		}
	}

	// A scope per demo, so a failed save can't poison the next one. The timeline is read past the cache that serves the
	// pages people are viewing.
	private async Task<bool> ComputeAsync(Guid demoId, CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		var demo = await dbContext.TrainingDemos.FirstOrDefaultAsync(d => d.Id == demoId, cancellationToken);
		if (demo is null)
		{
			return false;
		}

		await using var stream = await fileStorage.OpenReadAsync(demo.TimelineObjectKey, cancellationToken);
		var timeline = (await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken)).Timeline;

		demo.TeamStatsJson = ProDemoMetrics.UnusableReason(timeline) is null ? TeamStatsJson.Serialize(timeline) : null;
		demo.TeamStatsVersion = TeamStatsJson.Version;
		await dbContext.SaveChangesAsync(cancellationToken);
		return true;
	}

	// False when the lock stayed busy, so it is worth trying again.
	private async Task<bool> TryRecalculateAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

		var benchmarkLock = scope.ServiceProvider.GetRequiredService<IProBenchmarkLock>();
		await using var transaction = await benchmarkLock.AcquireAsync(cancellationToken);
		if (transaction is null)
		{
			return false;
		}

		await TeamBenchmarkStore.RecalculateAsync(dbContext, cancellationToken);
		await dbContext.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync();
		return true;
	}

	#endregion
}
