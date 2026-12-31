#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetModelVersions;

/// <summary>Handles <see cref="GetModelVersionsQuery"/>.</summary>
public class GetModelVersionsHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetModelVersionsQuery, ErrorOr<ModelVersionsDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ModelVersionsDto>> Handle(GetModelVersionsQuery request, CancellationToken cancellationToken)
	{
		// The model and split JSON are large and not shown, so they stay in the database.
		var versions = await dbContext.RoundModelVersions.AsNoTracking()
			.OrderByDescending(v => v.Number)
			.Select(v => new
			{
				v.Id,
				v.Number,
				v.CreatedAtUtc,
				v.DemoCount,
				v.MatchCount,
				v.RoundCount,
				v.OwnMatchCount,
				v.Passed,
				v.IsActive,
				v.FeatureVersion,
				v.EvaluationJson
			})
			.ToListAsync(cancellationToken);
		var trainingJobId = await dbContext.BackgroundJobs.AsNoTracking()
			.Where(j => j.Kind == JobKinds.TrainRoundModel
				&& (j.Status == BackgroundJobStatus.Queued || j.Status == BackgroundJobStatus.Running))
			.OrderByDescending(j => j.CreatedAtUtc)
			.Select(j => (Guid?)j.Id)
			.FirstOrDefaultAsync(cancellationToken);

		return new ModelVersionsDto(
			versions.Select(v => new ModelVersionDto(
				v.Id, v.Number, v.CreatedAtUtc, v.DemoCount, v.MatchCount, v.RoundCount, v.OwnMatchCount,
				v.Passed, v.IsActive, v.FeatureVersion == RoundFeatures.Version,
				ActiveRoundModel.ReadEvaluation(v.EvaluationJson), v.OwnMatchCount > 0)).ToList(),
			trainingJobId);
	}

	#endregion
}
