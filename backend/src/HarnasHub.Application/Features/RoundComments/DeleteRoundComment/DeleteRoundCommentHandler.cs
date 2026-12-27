#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundComments.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundComments.DeleteRoundComment;

/// <summary>Handles <see cref="DeleteRoundCommentCommand"/>.</summary>
public class DeleteRoundCommentHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<DeleteRoundCommentCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(DeleteRoundCommentCommand request, CancellationToken cancellationToken)
	{
		var comment = await dbContext.RoundComments.FirstOrDefaultAsync(
			c => c.Id == request.CommentId && c.MatchResultId == request.MatchResultId, cancellationToken);
		if (comment is null)
		{
			return RoundCommentErrors.NotFound;
		}

		var isStaff = currentUser.IsCoach || currentUser.Role == nameof(AccessLevel.Manager);
		if (!isStaff && comment.AuthorUserId != currentUser.UserId)
		{
			return RoundCommentErrors.NotYours;
		}

		dbContext.RoundComments.Remove(comment);
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("round-comments", cancellationToken);

		return Result.Success;
	}

	#endregion
}
