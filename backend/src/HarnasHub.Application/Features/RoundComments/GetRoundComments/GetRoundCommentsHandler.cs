#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundComments.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundComments.GetRoundComments;

/// <summary>Handles <see cref="GetRoundCommentsQuery"/>.</summary>
public class GetRoundCommentsHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetRoundCommentsQuery, ErrorOr<List<RoundCommentDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<RoundCommentDto>>> Handle(GetRoundCommentsQuery request, CancellationToken cancellationToken)
	{
		var comments = await dbContext.RoundComments.AsNoTracking()
			.Where(c => c.MatchResultId == request.MatchResultId)
			.OrderBy(c => c.RoundNumber).ThenBy(c => c.CreatedAtUtc)
			.ToListAsync(cancellationToken);
		var userIds = comments.Select(c => c.AuthorUserId)
			.Concat(comments.Where(c => c.TaggedUserId != null).Select(c => c.TaggedUserId!.Value))
			.Distinct()
			.ToList();
		var names = await dbContext.Users.AsNoTracking()
			.Where(u => userIds.Contains(u.Id))
			.ToDictionaryAsync(u => u.Id, u => u.InGameNickname ?? u.DisplayName, cancellationToken);
		var isStaff = currentUser.IsCoach || currentUser.Role == nameof(AccessLevel.Manager);

		return comments
			.Select(c => new RoundCommentDto(
				c.Id,
				c.RoundNumber,
				c.Text,
				names.GetValueOrDefault(c.AuthorUserId, "Były członek"),
				c.TaggedUserId,
				c.TaggedUserId is { } tagged ? names.GetValueOrDefault(tagged) : null,
				c.CreatedAtUtc,
				isStaff || c.AuthorUserId == currentUser.UserId))
			.ToList();
	}

	#endregion
}
