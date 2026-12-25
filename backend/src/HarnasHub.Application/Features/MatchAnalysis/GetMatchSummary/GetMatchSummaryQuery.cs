#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetMatchSummary;

/// <summary>Produces the rule-based summary of one match, ranked by the coaches' earlier ratings.</summary>
public record GetMatchSummaryQuery(Guid MatchResultId) : IRequest<ErrorOr<MatchSummaryDto>>;
