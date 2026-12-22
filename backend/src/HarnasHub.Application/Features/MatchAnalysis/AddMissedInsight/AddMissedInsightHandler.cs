#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.AddMissedInsight;

/// <summary>Handles <see cref="AddMissedInsightCommand"/>; only matches with a timeline can collect findings.</summary>
public class AddMissedInsightHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<AddMissedInsightCommand, ErrorOr<InsightRatingDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<InsightRatingDto>> Handle(AddMissedInsightCommand request, CancellationToken cancellationToken)
	{
		if (!await dbContext.MatchDemoAnalyses.AnyAsync(a => a.MatchResultId == request.MatchResultId, cancellationToken))
		{
			return MatchAnalysisErrors.TimelineNotFound;
		}

		var now = DateTime.UtcNow;
		var rating = new MatchInsightRating
		{
			Id = Guid.NewGuid(),
			MatchResultId = request.MatchResultId,
			Comment = request.Text.Trim(),
			Importance = request.Importance,
			RulesVersion = MatchInsightRules.Version,
			RatedByUserId = currentUser.UserId,
			CreatedAtUtc = now,
			UpdatedAtUtc = now
		};
		dbContext.MatchInsightRatings.Add(rating);
		await dbContext.SaveChangesAsync(cancellationToken);

		return InsightRatingDto.From(rating, currentUser.UserId);
	}

	#endregion
}
