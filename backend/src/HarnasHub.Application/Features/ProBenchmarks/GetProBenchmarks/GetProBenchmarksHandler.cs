#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProBenchmarks;

/// <summary>Handles <see cref="GetProBenchmarksQuery"/> from the precomputed rows.</summary>
public class GetProBenchmarksHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetProBenchmarksQuery, ErrorOr<ProBenchmarksDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ProBenchmarksDto>> Handle(GetProBenchmarksQuery request, CancellationToken cancellationToken)
	{
		var rows = await dbContext.ProBenchmarks.AsNoTracking().ToListAsync(cancellationToken);
		var demos = await dbContext.TrainingDemos.CountAsync(d => d.PlayerMetricsJson != null, cancellationToken);
		var rolePlayers = await dbContext.ProPlayerRoles.Select(r => r.PlayerKey).Distinct().CountAsync(cancellationToken);
		var values = rows
			.OrderBy(r => r.MapName).ThenBy(r => r.Side).ThenBy(r => r.Role)
			.ThenBy(r => r.MetricId).ThenBy(r => r.Variant, StringComparer.Ordinal)
			.Select(r => new ProBenchmarkDto(
				r.MapName, r.Side, r.Role, (PlayerMetricId)r.MetricId, r.Variant.Length == 0 ? null : r.Variant,
				r.Median, r.Percentile25, r.Percentile75, r.Players, r.PlayersSeen, r.Samples,
				PlayerMetricRules.MinimumSample((PlayerMetricId)r.MetricId)))
			.ToList();

		return new ProBenchmarksDto(BenchmarkRow.DefaultMinimumPlayers, demos, rolePlayers, values);
	}

	#endregion
}
