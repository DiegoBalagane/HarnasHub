#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ShareCoachNote;

/// <summary>Shows one coach finding to the players of the match, or hides it again. Coach/Manager only.</summary>
public record ShareCoachNoteCommand(Guid MatchResultId, Guid RatingId, bool Shared) : IRequest<ErrorOr<Success>>;
