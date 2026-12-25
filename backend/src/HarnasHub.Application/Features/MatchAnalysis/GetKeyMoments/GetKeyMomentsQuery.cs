#region Usings

using ErrorOr;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetKeyMoments;

/// <summary>Reads a match's key moments as the caller is allowed to see them.</summary>
public record GetKeyMomentsQuery(Guid MatchResultId) : IRequest<ErrorOr<KeyMomentsDto>>;
