#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;
using HarnasHub.Application.Features.Results.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.RevokeKeyMoments;

/// <summary>Handles <see cref="RevokeKeyMomentsCommand"/> by deleting the approval file, whatever the model's state.</summary>
public class RevokeKeyMomentsHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IRealtimeNotifier realtimeNotifier,
	ILogger<RevokeKeyMomentsHandler> logger) : IRequestHandler<RevokeKeyMomentsCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(RevokeKeyMomentsCommand request, CancellationToken cancellationToken)
	{
		if (!await dbContext.MatchResults.AnyAsync(r => r.Id == request.MatchResultId, cancellationToken))
		{
			return ResultErrors.MatchNotFound;
		}

		if (!fileStorage.IsConfigured)
		{
			return ResultErrors.StorageNotConfigured;
		}

		try
		{
			await fileStorage.DeleteAsync(StorageKeys.KeyMomentsApproval(request.MatchResultId), cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Nie udało się cofnąć akceptacji kluczowych momentów meczu {MatchResultId}", request.MatchResultId);
			return KeyMomentsErrors.ApprovalNotSaved;
		}

		await realtimeNotifier.NotifyAsync($"match-analysis:{request.MatchResultId}", cancellationToken);
		return Result.Success;
	}

	#endregion
}
