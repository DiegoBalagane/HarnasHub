#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.BackgroundServices;

/// <summary>Runs once per application start: computes player metrics from the stored timelines of matches that have none
/// yet. Once every match has its rows it does nothing but one query.</summary>
public class PlayerMetricBackfillService(
	IServiceScopeFactory scopeFactory, IFileStorage fileStorage, ILogger<PlayerMetricBackfillService> logger) : BackgroundService
{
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
			logger.LogWarning(ex, "Nie udało się uzupełnić metryk graczy");
		}
	}

	#endregion

	#region Private Methods

	private async Task BackfillAsync(CancellationToken cancellationToken)
	{
		IReadOnlyList<(Guid MatchResultId, IReadOnlyList<long> ExcludedSteamIds)> pending;
		using (var scope = scopeFactory.CreateScope())
		{
			pending = await PlayerMetricBackfill.FindPendingAsync(
				scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(), cancellationToken);
		}

		foreach (var (matchResultId, excluded) in pending)
		{
			// A scope per match, so a failed save can't poison the next one.
			using var scope = scopeFactory.CreateScope();
			try
			{
				await PlayerMetricStore.RecomputeAsync(
					scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
					fileStorage, logger, matchResultId, excluded, cancellationToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				logger.LogWarning(ex, "Nie udało się przeliczyć metryk meczu {MatchResultId}", matchResultId);
			}
		}

		if (pending.Count > 0)
		{
			logger.LogInformation("Sprawdzono {Count} meczów bez metryk graczy", pending.Count);
		}
	}

	#endregion
}
