#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetAiInsights;

/// <summary>Reads the stored model-based findings of one match; never calls the model.</summary>
public record GetAiInsightsQuery(Guid MatchResultId) : IRequest<ErrorOr<AiInsightReportDto>>;
