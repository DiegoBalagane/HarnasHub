#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetCoachNotes;

/// <summary>Handles <see cref="GetCoachNotesQuery"/>: only what was shared ever leaves the server.</summary>
public class GetCoachNotesHandler(IApplicationDbContext dbContext, IFileStorage fileStorage)
	: IRequestHandler<GetCoachNotesQuery, ErrorOr<IReadOnlyList<CoachNoteDto>>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<IReadOnlyList<CoachNoteDto>>> Handle(GetCoachNotesQuery request, CancellationToken cancellationToken)
	{
		var shared = await SharedCoachNotesStore.ReadAsync(fileStorage, request.MatchResultId, cancellationToken);
		if (shared.Count == 0)
		{
			return Array.Empty<CoachNoteDto>();
		}

		var ids = shared.ToList();
		var notes = await dbContext.MatchInsightRatings.AsNoTracking()
			.Where(r => r.MatchResultId == request.MatchResultId && r.InsightCode == null && ids.Contains(r.Id))
			.OrderByDescending(r => r.Importance ?? 0).ThenBy(r => r.CreatedAtUtc)
			.ToListAsync(cancellationToken);

		return notes.Select(r => new CoachNoteDto(r.Id, r.Comment ?? string.Empty, r.Importance)).ToList();
	}

	#endregion
}
