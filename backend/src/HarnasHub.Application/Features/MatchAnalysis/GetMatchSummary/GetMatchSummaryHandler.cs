#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetMatchSummary;

/// <summary>Handles <see cref="GetMatchSummaryQuery"/> from the stored timeline, the rating history and the pro reference values.</summary>
public class GetMatchSummaryHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetMatchSummaryHandler> logger)
	: IRequestHandler<GetMatchSummaryQuery, ErrorOr<MatchSummaryDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<MatchSummaryDto>> Handle(GetMatchSummaryQuery request, CancellationToken cancellationToken)
	{
		var timeline = await MatchTimelineLoader.LoadAsync(dbContext, fileStorage, logger, request.MatchResultId, cancellationToken);
		if (timeline.IsError)
		{
			return timeline.Errors;
		}

		var ratings = await InsightRatingHistory.LoadAsync(dbContext, request.MatchResultId, cancellationToken);

		var summary = MatchSummaryBuilder.Build(timeline.Value, ratings);

		return summary.Status == MatchSummaryStatus.Ready
			? summary with { ProComparisons = await CompareAsync(request.MatchResultId, timeline.Value.MapName, cancellationToken) }
			: summary;
	}

	#endregion

	#region Private Methods

	private async Task<IReadOnlyList<ProComparisonDto>> CompareAsync(Guid matchResultId, string? mapName, CancellationToken cancellationToken)
	{
		var values = await dbContext.ProBenchmarks.AsNoTracking()
			.Where(b => b.Role == null && b.Median != null)
			.ToListAsync(cancellationToken);
		if (values.Count == 0)
		{
			return [];
		}

		var ours = await dbContext.PlayerMatchMetrics.AsNoTracking()
			.Where(m => m.MatchResultId == matchResultId)
			.ToListAsync(cancellationToken);

		return ProComparisonBuilder.Build(Enum.TryParse<MapName>(mapName, out var map) ? map : null, ours, values);
	}

	#endregion
}
