#region Usings

using System.Text.Json;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProDemos;

/// <summary>Handles <see cref="GetProDemosQuery"/>, newest first.</summary>
public class GetProDemosHandler(IApplicationDbContext dbContext, IFileStorage fileStorage)
	: IRequestHandler<GetProDemosQuery, ErrorOr<ProDemosDto>>
{
	#region Public Fields

	/// <summary>How long a failed or duplicate upload stays listed.</summary>
	public static readonly TimeSpan JobHistory = TimeSpan.FromDays(7);

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ProDemosDto>> Handle(GetProDemosQuery request, CancellationToken cancellationToken)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking()
			.OrderByDescending(d => d.CreatedAtUtc)
			.Select(d => new TrainingDemoDto(
				d.Id, d.MapName, d.RawMapName, d.RoundsCount, d.PlayedAtUtc, d.Source, d.CreatedAtUtc, d.PlayerMetricsJson != null, d.FileName))
			.ToListAsync(cancellationToken);

		var since = DateTime.UtcNow - JobHistory;
		var jobs = await dbContext.BackgroundJobs.AsNoTracking()
			.Where(j => j.Kind == JobKinds.AnalyzeTrainingDemo && j.CreatedAtUtc >= since)
			.OrderByDescending(j => j.CreatedAtUtc)
			.ToListAsync(cancellationToken);

		return new ProDemosDto(
			fileStorage.IsConfigured,
			demos,
			jobs.Select(ToDto)
				// An upload that added its demo without a warning is already in the demo list.
				.Where(j => j.Status != BackgroundJobStatus.Succeeded || j.DuplicateReason is not null || j.Warning is not null)
				.ToList());
	}

	#endregion

	#region Private Methods

	private static ProDemoJobDto ToDto(BackgroundJob job)
	{
		var fileName = JsonSerializer.Deserialize<AnalyzeTrainingDemoCommand>(job.PayloadJson, JobJson.Options)?.FileName;
		var result = job.ResultJson is { Length: > 0 } json
			? JsonSerializer.Deserialize<TrainingDemoAnalysisDto>(json, JobJson.Options)
			: null;

		return new ProDemoJobDto(
			job.Id, fileName, job.Status, job.Progress, job.Stage, job.ErrorMessage, result?.DuplicateReason, job.CreatedAtUtc, result?.Warning);
	}

	#endregion
}
