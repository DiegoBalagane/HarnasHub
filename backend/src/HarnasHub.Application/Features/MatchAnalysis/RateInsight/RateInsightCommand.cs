#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.RateInsight;

/// <summary>Saves (or replaces) the caller's verdict on one rule-based insight of a match.</summary>
public record RateInsightCommand(Guid MatchResultId, string InsightCode, InsightVerdict Verdict, int? Importance, string? Comment)
	: IRequest<ErrorOr<InsightRatingDto>>;
