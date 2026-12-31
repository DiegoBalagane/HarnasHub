#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.BackgroundServices;

/// <summary>Runs once per application start: recalculates the pro reference values from the stored metrics, so a change of
/// the aggregation rules reaches values computed before it. Needs no file storage.</summary>
public class ProBenchmarkRecalculationService(
	IServiceScopeFactory scopeFactory, ILogger<ProBenchmarkRecalculationService> logger, TimeSpan? retryDelay = null)
	: BackgroundService
{
	#region Public Fields

	/// <summary>Tries before the recalculation is given up while another one holds the lock.</summary>
	public const int Attempts = 5;

	#endregion

	#region Private Fields

	private readonly TimeSpan _retryDelay = retryDelay ?? TimeSpan.FromSeconds(5);

	#endregion

	#region Protected Methods

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		// Without it the host's startup would wait for the recalculation's synchronous part.
		await Task.Yield();

		try
		{
			for (var attempt = 1; !await TryRecalculateAsync(stoppingToken); attempt++)
			{
				if (attempt == Attempts)
				{
					logger.LogWarning(
						"Nie przeliczono wartości odniesienia z demek pro: po {Attempts} próbach wciąż trwa inne przeliczanie",
						Attempts);
					return;
				}

				await Task.Delay(_retryDelay, stoppingToken);
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// An unhandled exception here would stop the whole application.
			logger.LogWarning(ex, "Nie udało się przeliczyć wartości odniesienia z demek pro");
		}
	}

	#endregion

	#region Private Methods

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

		var players = await dbContext.TrainingDemos.AnyAsync(d => d.PlayerMetricsJson != null, cancellationToken);
		var teams = await dbContext.TrainingDemos.AnyAsync(d => d.TeamStatsJson != null, cancellationToken);
		if (!players && !teams)
		{
			return true;
		}

		if (players)
		{
			await ProBenchmarkStore.RecalculateAsync(dbContext, cancellationToken);
		}

		if (teams)
		{
			await TeamBenchmarkStore.RecalculateAsync(dbContext, cancellationToken);
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync();
		return true;
	}

	#endregion
}
