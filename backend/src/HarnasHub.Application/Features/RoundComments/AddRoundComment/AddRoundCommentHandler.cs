#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundComments.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundComments.AddRoundComment;

/// <summary>Handles <see cref="AddRoundCommentCommand"/>.</summary>
public class AddRoundCommentHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<AddRoundCommentCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(AddRoundCommentCommand request, CancellationToken cancellationToken)
	{
		if (!await dbContext.MatchResults.AnyAsync(r => r.Id == request.MatchResultId, cancellationToken))
		{
			return RoundCommentErrors.MatchNotFound;
		}

		if (request.TaggedUserId is { } tagged && !await dbContext.Users.AnyAsync(u => u.Id == tagged, cancellationToken))
		{
			return RoundCommentErrors.PlayerNotFound;
		}

		dbContext.RoundComments.Add(new RoundComment
		{
			Id = Guid.NewGuid(),
			MatchResultId = request.MatchResultId,
			RoundNumber = request.RoundNumber,
			Text = request.Text.Trim(),
			AuthorUserId = currentUser.UserId,
			TaggedUserId = request.TaggedUserId,
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("round-comments", cancellationToken);

		return Result.Success;
	}

	#endregion
}
