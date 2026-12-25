#region Usings

using ErrorOr;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GenerateOpponentAiSummary;

/// <summary>Writes a model-based summary of an opponent; runs as a background job. Coach/Manager only, enforced at the endpoint.</summary>
public record GenerateOpponentAiSummaryCommand(string Name) : IRequest<ErrorOr<OpponentAiSummaryDto>>;
