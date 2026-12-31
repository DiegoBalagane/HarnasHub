#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Application.Features.RoundModel.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.RoundModel.DeleteTrainingDemo;

/// <summary>Handles <see cref="DeleteTrainingDemoCommand"/>: the row (with the reference values recalculated) first, then the file.</summary>
public class DeleteTrainingDemoHandler(
	IApplicationDbContext dbContext, IFileStorage fileStorage, IProBenchmarkLock benchmarkLock,
	ILogger<DeleteTrainingDemoHandler> logger) : IRequestHandler<DeleteTrainingDemoCommand, ErrorOr<Deleted>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Deleted>> Handle(DeleteTrainingDemoCommand request, CancellationToken cancellationToken)
	{
		var demo = await dbContext.TrainingDemos.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);
		if (demo is null)
		{
			return RoundModelErrors.DemoNotFound();
		}

		await using (var transaction = await benchmarkLock.AcquireAsync(cancellationToken))
		{
			if (transaction is null)
			{
				return ProBenchmarkErrors.RecalculationBusy();
			}

			await ProBenchmarkStore.RecalculateAsync(dbContext, cancellationToken, removedDemoId: demo.Id);
			await TeamBenchmarkStore.RecalculateAsync(dbContext, cancellationToken, removedDemoId: demo.Id);
			dbContext.TrainingDemos.Remove(demo);
			await dbContext.SaveChangesAsync(cancellationToken);
			await transaction.CommitAsync();
		}

		if (fileStorage.IsConfigured)
		{
			try
			{
				await fileStorage.DeleteAsync(demo.TimelineObjectKey, CancellationToken.None);
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Nie udało się usunąć osi czasu demki treningowej {ObjectKey}", demo.TimelineObjectKey);
			}
		}

		return Result.Deleted;
	}

	#endregion
}
