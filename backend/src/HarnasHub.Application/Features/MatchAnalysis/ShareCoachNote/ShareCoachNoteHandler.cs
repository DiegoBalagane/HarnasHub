#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ShareCoachNote;

/// <summary>Handles <see cref="ShareCoachNoteCommand"/>; only findings a coach wrote can be shared, never verdicts.</summary>
public class ShareCoachNoteHandler(IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<ShareCoachNoteHandler> logger)
	: IRequestHandler<ShareCoachNoteCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(ShareCoachNoteCommand request, CancellationToken cancellationToken)
	{
		var exists = await dbContext.MatchInsightRatings.AnyAsync(
			r => r.Id == request.RatingId && r.MatchResultId == request.MatchResultId && r.InsightCode == null,
			cancellationToken);
		if (!exists)
		{
			return MatchAnalysisErrors.RatingNotFound;
		}

		if (!fileStorage.IsConfigured)
		{
			return MatchAnalysisErrors.SharingUnavailable;
		}

		try
		{
			await SharedCoachNotesStore.SetAsync(fileStorage, request.MatchResultId, request.RatingId, request.Shared, cancellationToken);
			return Result.Success;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Nie udało się zapisać udostępnienia uwag meczu {MatchResultId}", request.MatchResultId);
			return MatchAnalysisErrors.SharingUnavailable;
		}
	}

	#endregion
}
