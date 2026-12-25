#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.CancelTraining;

/// <summary>Handles <see cref="CancelRoundModelTrainingCommand"/>: a running job is signalled, a queued one is closed here
/// so the worker never starts it.</summary>
public class CancelRoundModelTrainingHandler(
	IApplicationDbContext dbContext, JobCancellations cancellations, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<CancelRoundModelTrainingCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(CancelRoundModelTrainingCommand request, CancellationToken cancellationToken)
	{
		var jobs = await dbContext.BackgroundJobs.AsNoTracking()
			.Where(j => j.Kind == JobKinds.TrainRoundModel
				&& (j.Status == BackgroundJobStatus.Queued || j.Status == BackgroundJobStatus.Running))
			.Select(j => new { j.Id, j.Status, j.RequestedByUserId })
			.ToListAsync(cancellationToken);

		foreach (var job in jobs)
		{
			cancellations.Cancel(job.Id);
			if (job.Status == BackgroundJobStatus.Queued)
			{
				await JobStateStore.CompleteAsync(
					dbContext, job.Id, JobOutcome.Failure(JobOutcome.CancelledMessage), DateTime.UtcNow, cancellationToken);
				await JobTopics.NotifyAsync(realtimeNotifier, job.Id, job.RequestedByUserId);
			}
		}

		return Result.Success;
	}

	#endregion
}
