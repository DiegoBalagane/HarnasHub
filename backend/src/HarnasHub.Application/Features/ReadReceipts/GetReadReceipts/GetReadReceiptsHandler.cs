#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ReadReceipts.GetReadReceipts;

/// <summary>Handles <see cref="GetReadReceiptsQuery"/>.</summary>
public class GetReadReceiptsHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetReadReceiptsQuery, ErrorOr<ReadReceiptsDto>>
{
	#region Public Methods

	public async Task<ErrorOr<ReadReceiptsDto>> Handle(GetReadReceiptsQuery request, CancellationToken cancellationToken)
	{
		var readers = (await dbContext.ReadReceipts
				.Where(r => r.Kind == request.Kind && r.TargetId == request.TargetId)
				.Select(r => r.UserId)
				.ToListAsync(cancellationToken))
			.ToHashSet();
		var squad = await dbContext.Users.AsNoTracking()
			.WherePlaysInSquad()
			.OrderBy(u => u.DisplayName)
			.Select(u => new { u.Id, u.DisplayName, u.InGameNickname })
			.ToListAsync(cancellationToken);

		return new ReadReceiptsDto(
			readers.Contains(currentUser.UserId),
			squad.Where(u => readers.Contains(u.Id)).Select(u => u.InGameNickname ?? u.DisplayName).ToList(),
			squad.Where(u => !readers.Contains(u.Id)).Select(u => u.InGameNickname ?? u.DisplayName).ToList());
	}

	#endregion
}
