#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.Shared;
using HarnasHub.Application.Features.SteamLink.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.SteamLink.StartSteamLink;

/// <summary>Handles <see cref="StartSteamLinkCommand"/>: replaces the caller's pending attempt and returns the Steam address.</summary>
public class StartSteamLinkHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	ISteamOpenIdClient steamClient,
	ISteamLinkStateProtector stateProtector)
	: IRequestHandler<StartSteamLinkCommand, ErrorOr<SteamLinkStartDto>>
{
	#region Public Methods

	public async Task<ErrorOr<SteamLinkStartDto>> Handle(StartSteamLinkCommand request, CancellationToken cancellationToken)
	{
		if (!steamClient.IsConfigured)
		{
			return SteamLinkErrors.NotConfigured;
		}

		var userId = currentUser.UserId;

		if (!await dbContext.Users.AnyAsync(u => u.Id == userId, cancellationToken))
		{
			return RosterErrors.UserNotFound;
		}

		var state = stateProtector.Create(userId);

		dbContext.SteamLinkAttempts.RemoveRange(
			await dbContext.SteamLinkAttempts.Where(a => a.UserId == userId).ToListAsync(cancellationToken));
		dbContext.SteamLinkAttempts.Add(new SteamLinkAttempt
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			NonceHash = state.NonceHash,
			ExpiresAtUtc = state.ExpiresAtUtc,
		});

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException)
		{
			// Two parallel starts: the other one won the single row per user.
			return SteamLinkErrors.TryAgain;
		}

		return new SteamLinkStartDto(steamClient.BuildAuthorizationUrl(state.State));
	}

	#endregion
}
