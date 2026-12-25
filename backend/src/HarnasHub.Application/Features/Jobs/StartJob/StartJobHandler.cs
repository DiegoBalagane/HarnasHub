#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Jobs.StartJob;

/// <summary>Handles <see cref="StartJobCommand"/>: validates the wrapped request up front (so bad input is still a 400),
/// persists the job as Queued — before enqueueing, so the worker always finds the row — and returns its id.</summary>
public class StartJobHandler(
	IApplicationDbContext dbContext,
	IJobQueue jobQueue,
	ICurrentUserService currentUser,
	IServiceProvider services) : IRequestHandler<StartJobCommand, ErrorOr<JobAcceptedDto>>
{
	#region Public Fields

	/// <summary>How many queued or running jobs one user may have at once.</summary>
	public const int MaxActiveJobsPerUser = 10;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<JobAcceptedDto>> Handle(StartJobCommand request, CancellationToken cancellationToken)
	{
		if (JobRegistry.ByRequestType(request.Request.GetType()) is not { } definition)
		{
			return JobErrors.UnknownKind;
		}

		var errors = await definition.ValidateAsync(request.Request, services, cancellationToken);
		if (errors.Count > 0)
		{
			return errors;
		}

		if (definition.Exclusive && await dbContext.BackgroundJobs.AnyAsync(
			j => j.Kind == definition.Kind
				&& (j.Status == BackgroundJobStatus.Queued || j.Status == BackgroundJobStatus.Running),
			cancellationToken))
		{
			return JobErrors.AlreadyRunning;
		}

		var activeJobs = await dbContext.BackgroundJobs.CountAsync(
			j => j.RequestedByUserId == currentUser.UserId
				&& (j.Status == BackgroundJobStatus.Queued || j.Status == BackgroundJobStatus.Running),
			cancellationToken);
		if (activeJobs >= MaxActiveJobsPerUser)
		{
			return JobErrors.TooManyActive;
		}

		var job = new BackgroundJob
		{
			Id = Guid.NewGuid(),
			Kind = definition.Kind,
			Status = BackgroundJobStatus.Queued,
			Progress = 0,
			Stage = "W kolejce",
			RequestedByUserId = currentUser.UserId,
			PayloadJson = definition.SerializePayload(request.Request),
			CreatedAtUtc = DateTime.UtcNow
		};

		dbContext.BackgroundJobs.Add(job);
		await dbContext.SaveChangesAsync(cancellationToken);
		jobQueue.Enqueue(job.Id, definition.Lane);

		return new JobAcceptedDto(job.Id);
	}

	#endregion
}
