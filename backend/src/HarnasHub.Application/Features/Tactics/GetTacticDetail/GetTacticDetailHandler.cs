using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Tactics.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Tactics.GetTacticDetail;

/// <summary>Handles <see cref="GetTacticDetailQuery"/>.</summary>
public class GetTacticDetailHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetTacticDetailQuery, ErrorOr<TacticDetailDto>>
{
	#region Public Methods

	public async Task<ErrorOr<TacticDetailDto>> Handle(GetTacticDetailQuery request, CancellationToken cancellationToken)
	{
		var tactic = await dbContext.Tactics.AsNoTracking()
			.FirstOrDefaultAsync(t => t.Id == request.TacticId, cancellationToken);

		if (tactic is null)
		{
			return TacticErrors.NotFound;
		}

		return await TacticContentReader.ReadAsync(dbContext, tactic, currentUser.UserId, cancellationToken);
	}

	#endregion
}
