#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.BackgroundServices;

/// <summary>Runs once per application start: recalculates the pro reference values from the stored metrics, so a change of
/// the aggregation rules reaches values computed before it. Needs no file storage.</summary>
public class ProBenchmarkRecalculationService(
	IServiceScopeFactory scopeFactory, ILogger<ProBenchmarkRecalculationService> logger) : BackgroundService
{
	#region Protected Methods

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		// Without it the host's startup would wait for the recalculation's synchronous part.
		await Task.Yield();

		try
		{
			await RecalculateAsync(stoppingToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// An unhandled exception here would stop the whole application.
			logger.LogWarning(ex, "Nie udało się przeliczyć wartości odniesienia z demek pro");
		}
	}

	#endregion

	#region Private Methods

	private async Task RecalculateAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

		var benchmarkLock = scope.ServiceProvider.GetRequiredService<IProBenchmarkLock>();
		await using var transaction = await benchmarkLock.AcquireAsync(cancellationToken);
		if (!await dbContext.TrainingDemos.AnyAsync(d => d.PlayerMetricsJson != null, cancellationToken))
		{
			return;
		}

		await ProBenchmarkStore.RecalculateAsync(dbContext, cancellationToken);
		await dbContext.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync();
	}

	#endregion
}
