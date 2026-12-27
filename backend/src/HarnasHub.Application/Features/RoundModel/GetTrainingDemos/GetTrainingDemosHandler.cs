#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.GetTrainingDemos;

/// <summary>Handles <see cref="GetTrainingDemosQuery"/>, newest upload first.</summary>
public class GetTrainingDemosHandler(IApplicationDbContext dbContext, IFileStorage fileStorage)
	: IRequestHandler<GetTrainingDemosQuery, ErrorOr<TrainingDemosDto>>
{
	#region Public Fields

	/// <summary>Demos per map worth aiming for before the first training.</summary>
	public const int RecommendedDemosPerMap = 15;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<TrainingDemosDto>> Handle(GetTrainingDemosQuery request, CancellationToken cancellationToken)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking()
			.OrderByDescending(d => d.CreatedAtUtc)
			// Without the stored metrics, which the panel never shows.
			.Select(d => new TrainingDemoDto(
				d.Id, d.MapName, d.RawMapName, d.RoundsCount, d.PlayedAtUtc, d.Source, d.CreatedAtUtc, d.PlayerMetricsJson != null, d.FileName))
			.ToListAsync(cancellationToken);
		var summary = await TrainingDataSummary.LoadAsync(dbContext, fileStorage, cancellationToken);
		var maps = Enum.GetValues<MapName>()
			.Select(map => new MapDemoCountDto(map, demos.Count(d => d.MapName == map)))
			.ToList();

		return new TrainingDemosDto(
			fileStorage.IsConfigured,
			demos,
			maps,
			summary.OwnMatchCount,
			summary.MatchCount,
			summary.RoundCount,
			RoundModelThresholds.MinimumMatches,
			RoundModelThresholds.MinimumRounds,
			RecommendedDemosPerMap,
			summary.IsEnough);
	}

	#endregion
}
