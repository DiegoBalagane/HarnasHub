#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.DismissProDemoJob;

/// <summary>Handles <see cref="DismissProDemoJobCommand"/>; only finished jobs of pro demo uploads can be removed.</summary>
public class DismissProDemoJobHandler(IApplicationDbContext dbContext)
	: IRequestHandler<DismissProDemoJobCommand, ErrorOr<Deleted>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Deleted>> Handle(DismissProDemoJobCommand request, CancellationToken cancellationToken)
	{
		var job = await dbContext.BackgroundJobs.FirstOrDefaultAsync(
			j => j.Id == request.JobId
				&& j.Kind == JobKinds.AnalyzeTrainingDemo
				&& (j.Status == BackgroundJobStatus.Succeeded || j.Status == BackgroundJobStatus.Failed),
			cancellationToken);
		if (job is null)
		{
			return ProBenchmarkErrors.FailedJobNotFound();
		}

		dbContext.BackgroundJobs.Remove(job);
		await dbContext.SaveChangesAsync(cancellationToken);

		return Result.Deleted;
	}

	#endregion
}
