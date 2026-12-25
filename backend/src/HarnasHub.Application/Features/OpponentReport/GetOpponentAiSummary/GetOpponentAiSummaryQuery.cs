#region Usings

using ErrorOr;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentAiSummary;

/// <summary>Reads the stored model-written summary of an opponent; never calls the model.</summary>
public record GetOpponentAiSummaryQuery(string Name) : IRequest<ErrorOr<OpponentAiSummaryDto>>;
