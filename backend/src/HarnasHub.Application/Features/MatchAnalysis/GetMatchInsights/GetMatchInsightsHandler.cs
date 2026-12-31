#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetMatchInsights;

/// <summary>Handles <see cref="GetMatchInsightsQuery"/> by loading the timeline and the pro values and running
/// <see cref="MatchInsightRules"/>.</summary>
public class GetMatchInsightsHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetMatchInsightsHandler> logger)
	: IRequestHandler<GetMatchInsightsQuery, ErrorOr<IReadOnlyList<MatchInsightDto>>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<IReadOnlyList<MatchInsightDto>>> Handle(GetMatchInsightsQuery request, CancellationToken cancellationToken)
	{
		var match = await MatchTimelineLoader.LoadRawAsync(dbContext, fileStorage, logger, request.MatchResultId, cancellationToken);
		if (match.IsError)
		{
			return match.Errors;
		}

		var pro = await MatchProReference.LoadAsync(dbContext, match.Value, cancellationToken);
		return ErrorOrFactory.From(MatchInsightRules.Build(match.Value, pro));
	}

	#endregion
}
