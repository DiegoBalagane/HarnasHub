#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.RevokeKeyMoments;

/// <summary>Takes a match's key moments back from the team.</summary>
public record RevokeKeyMomentsCommand(Guid MatchResultId) : IRequest<ErrorOr<Success>>;
