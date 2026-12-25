#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Roster.UnlinkOwnSteam;

/// <summary>Handles <see cref="UnlinkOwnSteamCommand"/>: clears the link and any pending attempt; safe to repeat.</summary>
public class UnlinkOwnSteamHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UnlinkOwnSteamCommand, ErrorOr<TeamMemberDto>>
{
	#region Public Methods

	public async Task<ErrorOr<TeamMemberDto>> Handle(UnlinkOwnSteamCommand request, CancellationToken cancellationToken)
	{
		var userId = currentUser.UserId;
		var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

		if (user is null)
		{
			return RosterErrors.UserNotFound;
		}

		user.ChangeSteamId(null, null, request.PreviousBelongedToMember);
		dbContext.SteamLinkAttempts.RemoveRange(
			await dbContext.SteamLinkAttempts.Where(a => a.UserId == userId).ToListAsync(cancellationToken));
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("roster", cancellationToken);

		return user.ToTeamMemberDto();
	}

	#endregion
}
