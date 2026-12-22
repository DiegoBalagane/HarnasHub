#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.AddMissedInsight;

/// <summary>Adds a finding about a match that the rules did not produce.</summary>
public record AddMissedInsightCommand(Guid MatchResultId, string Text, int? Importance) : IRequest<ErrorOr<InsightRatingDto>>;
