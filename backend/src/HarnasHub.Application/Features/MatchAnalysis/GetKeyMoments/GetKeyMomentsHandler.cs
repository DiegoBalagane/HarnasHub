#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.GetKeyMoments;

/// <summary>Handles <see cref="GetKeyMomentsQuery"/>. A coach or manager gets everything with the approval state; anyone
/// else gets only what a still-valid approval shares, and otherwise the same empty answer whatever the reason.</summary>
public class GetKeyMomentsHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	ICurrentUserService currentUser,
	ILogger<GetKeyMomentsHandler> logger) : IRequestHandler<GetKeyMomentsQuery, ErrorOr<KeyMomentsDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<KeyMomentsDto>> Handle(GetKeyMomentsQuery request, CancellationToken cancellationToken) =>
		currentUser.IsCoach || currentUser.Role == "Manager"
			? await ForReviewerAsync(request.MatchResultId, cancellationToken)
			: await ForPlayerAsync(request.MatchResultId, cancellationToken);

	#endregion

	#region Private Methods

	private async Task<ErrorOr<KeyMomentsDto>> ForPlayerAsync(Guid matchResultId, CancellationToken cancellationToken)
	{
		var hidden = new KeyMomentsDto(KeyMomentsStatus.Hidden);
		var approval = await KeyMomentsApprovalStore.ReadAsync(fileStorage, logger, matchResultId, cancellationToken);
		if (approval is null)
		{
			return hidden;
		}

		var state = await KeyMomentsLoader.LoadAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		if (state.IsError || state.Value.Analysis is not { } analysis || state.Value.Fingerprint != approval.Fingerprint)
		{
			return hidden;
		}

		var unticked = analysis.Moments.Select(m => m.Id).Except(approval.MomentIds).ToHashSet();
		return new KeyMomentsDto(KeyMomentsStatus.Ready, analysis.Without(unticked));
	}

	private async Task<ErrorOr<KeyMomentsDto>> ForReviewerAsync(Guid matchResultId, CancellationToken cancellationToken)
	{
		var state = await KeyMomentsLoader.LoadAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		if (state.IsError)
		{
			return state.Errors;
		}

		if (state.Value.Analysis is not { } analysis)
		{
			return new KeyMomentsDto(state.Value.Status);
		}

		var approval = await KeyMomentsApprovalStore.ReadAsync(fileStorage, logger, matchResultId, cancellationToken);
		var current = approval?.Fingerprint == state.Value.Fingerprint ? approval : null;
		var approverName = current is null
			? null
			: await dbContext.Users.AsNoTracking()
				.Where(u => u.Id == current.ApprovedByUserId)
				.Select(u => u.DisplayName)
				.FirstOrDefaultAsync(cancellationToken);

		return new KeyMomentsDto(
			KeyMomentsStatus.Ready,
			analysis.Without(new HashSet<string>()),
			new KeyMomentsReviewDto(
				state.Value.Fingerprint!,
				current is not null,
				approval is not null && current is null,
				current?.ApprovedAtUtc,
				approverName,
				current is null ? [] : analysis.Moments.Select(m => m.Id).Except(current.MomentIds).ToList(),
				state.Value.TestedOnOwnMatches,
				state.Value.OwnMatchesWarning));
	}

	#endregion
}
