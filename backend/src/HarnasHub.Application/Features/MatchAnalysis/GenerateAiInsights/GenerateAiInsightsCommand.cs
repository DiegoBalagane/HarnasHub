#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GenerateAiInsights;

/// <summary>Writes model-based findings for one match; runs as a background job. Coach/Manager only, enforced at the endpoint.</summary>
public record GenerateAiInsightsCommand(Guid MatchResultId) : IRequest<ErrorOr<AiInsightReportDto>>;
