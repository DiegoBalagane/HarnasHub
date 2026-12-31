#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetMatchSummary;

/// <summary>Handles <see cref="GetMatchSummaryQuery"/> from the stored timeline, the rating history and the pro team values.</summary>
public class GetMatchSummaryHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetMatchSummaryHandler> logger)
	: IRequestHandler<GetMatchSummaryQuery, ErrorOr<MatchSummaryDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<MatchSummaryDto>> Handle(GetMatchSummaryQuery request, CancellationToken cancellationToken)
	{
		var match = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, request.MatchResultId, cancellationToken);
		if (match.IsError)
		{
			return match.Errors;
		}

		var ratings = await InsightRatingHistory.LoadAsync(dbContext, request.MatchResultId, cancellationToken);
		var pro = await MatchProReference.LoadAsync(dbContext, match.Value, cancellationToken);

		return MatchSummaryBuilder.Build(match.Value, pro, ratings);
	}

	#endregion
}
