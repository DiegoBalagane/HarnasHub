#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Entities;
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
		var values = rows
			.OrderBy(r => r.MapName).ThenBy(r => r.Side)
			.ThenBy(r => r.MetricId).ThenBy(r => r.Variant, StringComparer.Ordinal)
			.Select(r => new ProBenchmarkDto(
				r.MapName, r.Side, (PlayerMetricId)r.MetricId, r.Variant.Length == 0 ? null : r.Variant,
				r.Median, r.Percentile25, r.Percentile75, r.SmallSample, r.Players, r.PlayersSeen, r.Samples,
				MinimumSampleOf(r)))
			.ToList();

		return new ProBenchmarksDto(BenchmarkRow.DefaultMinimumPlayers, ProSampleRules.MinimumPlayerSample,
			ProSampleRules.MinimumTotalSample, demos, values);
	}

	#endregion

	#region Private Methods

	// The metric's own minimum for a full-sample value; a small one and a missing one use the fallback level.
	private static int MinimumSampleOf(ProBenchmark row) => row.Median is not null && !row.SmallSample
		? PlayerMetricRules.MinimumSample((PlayerMetricId)row.MetricId)
		: ProSampleRules.FallbackMinimumSample((PlayerMetricId)row.MetricId);

	#endregion
}
