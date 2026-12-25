#region Usings

using ErrorOr;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentDemoInsights;

/// <summary>Returns everything the opponent's demos tell (our matches against them plus uploaded demos).</summary>
public record GetOpponentDemoInsightsQuery(string Name) : IRequest<ErrorOr<OpponentDemoInsightsDto>>;
