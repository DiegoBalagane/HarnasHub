#region Usings

using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.Results.AnalyzeUploadedDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Jobs.CancelJob;

/// <summary>Handles <see cref="CancelJobCommand"/>: a running job is signalled, a queued one is closed here so the worker
/// never starts it, together with the upload it was waiting to read.</summary>
public class CancelJobHandler(
	IApplicationDbContext dbContext, ICurrentUserService currentUser, JobCancellations cancellations, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<CancelJobCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(CancelJobCommand request, CancellationToken cancellationToken)
	{
		var job = await dbContext.BackgroundJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == request.JobId, cancellationToken);
		if (job is null)
		{
			return JobErrors.NotFound;
		}

		if (job.RequestedByUserId != currentUser.UserId)
		{
			return JobErrors.Forbidden;
		}

		if (job.Status is not (BackgroundJobStatus.Queued or BackgroundJobStatus.Running))
		{
			return Result.Success;
		}

		cancellations.Cancel(job.Id);
		if (job.Status == BackgroundJobStatus.Queued)
		{
			await JobStateStore.CompleteAsync(
				dbContext, job.Id, JobOutcome.Failure(JobOutcome.CancelledMessage), DateTime.UtcNow, cancellationToken);
			DeleteUpload(job);
			await JobTopics.NotifyAsync(realtimeNotifier, job.Id, job.RequestedByUserId);
		}

		return Result.Success;
	}

	#endregion

	#region Private Methods

	private static void DeleteUpload(BackgroundJob job)
	{
		if (job.Kind != JobKinds.AnalyzeUploadedDemo)
		{
			return;
		}

		var payload = JsonSerializer.Deserialize<AnalyzeUploadedDemoCommand>(job.PayloadJson, JobJson.Options);
		if (payload is not null && UploadedDemoFiles.IsUploadTempPath(payload.FilePath))
		{
			UploadedDemoFiles.TryDelete(payload.FilePath);
		}
	}

	#endregion
}
