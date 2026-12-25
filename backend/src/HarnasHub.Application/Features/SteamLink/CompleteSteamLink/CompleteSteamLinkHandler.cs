#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.Shared;
using HarnasHub.Application.Features.SteamLink.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.SteamLink.CompleteSteamLink;

/// <summary>Handles <see cref="CompleteSteamLinkCommand"/>: checks the assertion, consumes the attempt, asks Steam and only then saves.</summary>
public class CompleteSteamLinkHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	ISteamOpenIdClient steamClient,
	ISteamLinkStateProtector stateProtector,
	IRealtimeNotifier realtimeNotifier,
	TimeProvider timeProvider,
	ILogger<CompleteSteamLinkHandler> logger)
	: IRequestHandler<CompleteSteamLinkCommand, ErrorOr<TeamMemberDto>>
{
	#region Public Methods

	public async Task<ErrorOr<TeamMemberDto>> Handle(CompleteSteamLinkCommand request, CancellationToken cancellationToken)
	{
		var userId = currentUser.UserId;

		if (request.Parameters.GetValueOrDefault("openid.mode") == "cancel")
		{
			return Fail(userId, SteamLinkErrors.Cancelled);
		}

		var nonceHash = stateProtector.ReadNonceHash(request.State, userId);

		if (nonceHash is null)
		{
			return Fail(userId, SteamLinkErrors.Expired);
		}

		var steamId = steamClient.ValidateAssertion(request.Parameters, request.State);

		if (steamId is null)
		{
			return Fail(userId, SteamLinkErrors.NotConfirmed);
		}

		// Spent before Steam is asked, so the same state can never be used twice.
		if (!await TryConsumeAttemptAsync(userId, nonceHash, cancellationToken))
		{
			return Fail(userId, SteamLinkErrors.Expired);
		}

		var verification = await steamClient.ConfirmAsync(request.Parameters, cancellationToken);

		if (verification != SteamVerification.Confirmed)
		{
			return Fail(userId, verification == SteamVerification.Unavailable
				? SteamLinkErrors.SteamUnavailable
				: SteamLinkErrors.NotConfirmed);
		}

		return await SaveAsync(userId, steamId, cancellationToken);
	}

	#endregion

	#region Private Methods

	private async Task<bool> TryConsumeAttemptAsync(Guid userId, string nonceHash, CancellationToken cancellationToken)
	{
		var attempt = await dbContext.SteamLinkAttempts
			.FirstOrDefaultAsync(a => a.UserId == userId && a.NonceHash == nonceHash, cancellationToken);

		if (attempt is null || attempt.ExpiresAtUtc <= timeProvider.GetUtcNow().UtcDateTime)
		{
			return false;
		}

		dbContext.SteamLinkAttempts.Remove(attempt);

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
			return true;
		}
		catch (DbUpdateConcurrencyException)
		{
			// A parallel request removed the row first.
			return false;
		}
	}

	private async Task<ErrorOr<TeamMemberDto>> SaveAsync(Guid userId, string steamId, CancellationToken cancellationToken)
	{
		var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

		if (user is null)
		{
			return RosterErrors.UserNotFound;
		}

		if (await IsTakenAsync(userId, steamId, cancellationToken))
		{
			return Fail(userId, RosterErrors.SteamAccountTaken);
		}

		user.ChangeSteamId(steamId, timeProvider.GetUtcNow().UtcDateTime);

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException)
		{
			// Lost the race against the unique index; anything else is a real failure.
			if (await IsTakenAsync(userId, steamId, cancellationToken))
			{
				return Fail(userId, RosterErrors.SteamAccountTaken);
			}

			throw;
		}

		await realtimeNotifier.NotifyAsync("roster", cancellationToken);
		logger.LogInformation("Połączono konto Steam użytkownika {UserId}", userId);

		return user.ToTeamMemberDto();
	}

	private Task<bool> IsTakenAsync(Guid userId, string steamId, CancellationToken cancellationToken) =>
		dbContext.Users.AsNoTracking().AnyAsync(u => u.SteamId64 == steamId && u.Id != userId, cancellationToken);

	private Error Fail(Guid userId, Error error)
	{
		logger.LogInformation("Łączenie ze Steam użytkownika {UserId} przerwane: {Code}", userId, error.Code);
		return error;
	}

	#endregion
}
