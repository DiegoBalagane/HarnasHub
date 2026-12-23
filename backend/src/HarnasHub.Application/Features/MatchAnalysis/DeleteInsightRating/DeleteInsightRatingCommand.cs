#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.DeleteInsightRating;

/// <summary>Removes one of the caller's own feedback entries.</summary>
public record DeleteInsightRatingCommand(Guid MatchResultId, Guid RatingId) : IRequest<ErrorOr<Success>>;
