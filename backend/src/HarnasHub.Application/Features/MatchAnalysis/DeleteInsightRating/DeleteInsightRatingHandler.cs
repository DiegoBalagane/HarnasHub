#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.DeleteInsightRating;

/// <summary>Handles <see cref="DeleteInsightRatingCommand"/>.</summary>
public class DeleteInsightRatingHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<DeleteInsightRatingCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(DeleteInsightRatingCommand request, CancellationToken cancellationToken)
	{
		var rating = await dbContext.MatchInsightRatings.FirstOrDefaultAsync(
			r => r.Id == request.RatingId && r.MatchResultId == request.MatchResultId && r.RatedByUserId == currentUser.UserId,
			cancellationToken);
		if (rating is null)
		{
			return MatchAnalysisErrors.RatingNotFound;
		}

		dbContext.MatchInsightRatings.Remove(rating);
		await dbContext.SaveChangesAsync(cancellationToken);
		return Result.Success;
	}

	#endregion
}
