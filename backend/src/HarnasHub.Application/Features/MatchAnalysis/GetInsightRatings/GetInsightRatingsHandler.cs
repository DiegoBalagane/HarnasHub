#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetInsightRatings;

/// <summary>Handles <see cref="GetInsightRatingsQuery"/>, oldest first.</summary>
public class GetInsightRatingsHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetInsightRatingsQuery, ErrorOr<IReadOnlyList<InsightRatingDto>>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<IReadOnlyList<InsightRatingDto>>> Handle(GetInsightRatingsQuery request, CancellationToken cancellationToken)
	{
		var ratings = await dbContext.MatchInsightRatings.AsNoTracking()
			.Where(r => r.MatchResultId == request.MatchResultId)
			.OrderBy(r => r.CreatedAtUtc)
			.ToListAsync(cancellationToken);

		return ratings.Select(r => InsightRatingDto.From(r, currentUser.UserId)).ToList();
	}

	#endregion
}
