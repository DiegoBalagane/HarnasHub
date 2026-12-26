#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetCoachNotes;

/// <summary>A coach finding the players may read.</summary>
public record CoachNoteDto(Guid Id, string Text, int? Importance);

/// <summary>The findings a coach shared for one match, most important first.</summary>
public record GetCoachNotesQuery(Guid MatchResultId) : IRequest<ErrorOr<IReadOnlyList<CoachNoteDto>>>;
