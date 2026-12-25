#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetMatchSummary;

/// <summary>Handles <see cref="GetMatchSummaryQuery"/> from the stored timeline and the rating history.</summary>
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

		return MatchSummaryBuilder.Build(timeline.Value, ratings);
	}

	#endregion
}
