using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Roster.SetSteamId64;

/// <summary>Handles <see cref="SetSteamId64Command"/> by storing the target user's SteamID64.</summary>
public class SetSteamId64Handler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<SetSteamId64Command, ErrorOr<TeamMemberDto>>
{
	#region Public Methods

	public async Task<ErrorOr<TeamMemberDto>> Handle(SetSteamId64Command request, CancellationToken cancellationToken)
	{
		var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

		if (user is null)
		{
			return RosterErrors.UserNotFound;
		}

		var steamId = string.IsNullOrWhiteSpace(request.SteamId64) ? null : request.SteamId64.Trim();

		// Saving the same value again keeps the Steam confirmation.
		if (steamId != user.SteamId64)
		{
			if (steamId is not null && await FindOwnerNameAsync(user.Id, steamId, cancellationToken) is { } owner)
			{
				return RosterErrors.SteamAccountTakenBy(owner);
			}

			user.ChangeSteamId(steamId, null, request.PreviousBelongedToMember);
		}

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException) when (steamId is not null)
		{
			// Lost the race against the unique index; anything else is a real failure.
			if (await FindOwnerNameAsync(user.Id, steamId, cancellationToken) is { } owner)
			{
				return RosterErrors.SteamAccountTakenBy(owner);
			}

			throw;
		}

		await realtimeNotifier.NotifyAsync("roster", cancellationToken);

		return user.ToTeamMemberDto();
	}

	#endregion

	#region Private Methods

	private Task<string?> FindOwnerNameAsync(Guid userId, string steamId, CancellationToken cancellationToken) =>
		dbContext.Users.AsNoTracking()
			.Where(u => u.SteamId64 == steamId && u.Id != userId)
			.Select(u => (string?)u.DisplayName)
			.FirstOrDefaultAsync(cancellationToken);

	#endregion
}
