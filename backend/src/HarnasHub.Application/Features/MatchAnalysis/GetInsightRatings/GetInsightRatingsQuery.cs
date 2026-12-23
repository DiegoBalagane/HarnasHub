#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetInsightRatings;

/// <summary>All coach feedback saved for one match.</summary>
public record GetInsightRatingsQuery(Guid MatchResultId) : IRequest<ErrorOr<IReadOnlyList<InsightRatingDto>>>;
