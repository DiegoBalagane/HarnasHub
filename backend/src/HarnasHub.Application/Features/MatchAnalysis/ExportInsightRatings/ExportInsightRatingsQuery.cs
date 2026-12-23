#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;

/// <summary>All coach feedback as an anonymised test set.</summary>
public record ExportInsightRatingsQuery : IRequest<ErrorOr<InsightTestSetDto>>;
