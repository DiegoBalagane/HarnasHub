#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;
using MediatR;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ApproveKeyMoments;

/// <summary>Handles <see cref="ApproveKeyMomentsCommand"/>: recomputes the moments and saves the approval only when the
/// coach saw exactly this state.</summary>
public class ApproveKeyMomentsHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	ICurrentUserService currentUser,
	IRealtimeNotifier realtimeNotifier,
	ILogger<ApproveKeyMomentsHandler> logger) : IRequestHandler<ApproveKeyMomentsCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(ApproveKeyMomentsCommand request, CancellationToken cancellationToken)
	{
		var state = await KeyMomentsLoader.LoadAsync(dbContext, fileStorage, logger, request.MatchResultId, cancellationToken);
		if (state.IsError)
		{
			return state.Errors;
		}

		if (state.Value.Analysis is not { } analysis || state.Value.Fingerprint != request.Fingerprint)
		{
			return KeyMomentsErrors.Changed;
		}

		var ids = request.MomentIds.Distinct().ToList();
		if (ids.Except(analysis.Moments.Select(m => m.Id)).Any())
		{
			return KeyMomentsErrors.UnknownMoment;
		}

		try
		{
			await KeyMomentsApprovalStore.SaveAsync(
				fileStorage,
				request.MatchResultId,
				new KeyMomentsApproval(currentUser.UserId, DateTime.UtcNow, ids, request.Fingerprint),
				cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Nie udało się zapisać akceptacji kluczowych momentów meczu {MatchResultId}", request.MatchResultId);
			return KeyMomentsErrors.ApprovalNotSaved;
		}

		await realtimeNotifier.NotifyAsync($"match-analysis:{request.MatchResultId}", cancellationToken);
		return Result.Success;
	}

	#endregion
}
