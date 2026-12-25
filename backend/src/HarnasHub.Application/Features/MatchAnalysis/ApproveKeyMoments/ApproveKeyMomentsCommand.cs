#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ApproveKeyMoments;

/// <summary>Shares the listed moments with the team. <paramref name="Fingerprint"/> is the one the coach was shown.</summary>
public record ApproveKeyMomentsCommand(Guid MatchResultId, string Fingerprint, IReadOnlyList<string> MomentIds) : IRequest<ErrorOr<Success>>;
