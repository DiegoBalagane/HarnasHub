#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Application.Features.RoundModel.GetTrainingDemos;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProCoverage;

/// <summary>Handles <see cref="GetProCoverageQuery"/>.</summary>
public class GetProCoverageHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetProCoverageQuery, ErrorOr<ProCoverageDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ProCoverageDto>> Handle(GetProCoverageQuery request, CancellationToken cancellationToken)
	{
		var demos = await dbContext.TrainingDemos.AsNoTracking()
			.Select(d => new { d.MapName, d.SeriesKey, d.TeamStatsVersion })
			.ToListAsync(cancellationToken);
		const int goal = GetTrainingDemosHandler.RecommendedDemosPerMap;

		var maps = Enum.GetValues<MapName>()
			.Select(map =>
			{
				var own = demos.Where(d => d.MapName == map).ToList();
				var series = own.Select(d => d.SeriesKey).Distinct().Count();
				return new ProMapCoverageDto(map, own.Count, series, ProCoverage.Status(own.Count, goal),
					ProCoverage.DemosNeeded(own.Count), ProCoverage.SeriesNeeded(series));
			})
			.OrderBy(m => m.Status)
			.ThenBy(m => m.Demos)
			.ThenBy(m => m.Map)
			.ToList();

		var pending = demos.Count(d => d.TeamStatsVersion is null || d.TeamStatsVersion < TeamStatsJson.Version);

		return new ProCoverageDto(goal, pending, maps);
	}

	#endregion
}
