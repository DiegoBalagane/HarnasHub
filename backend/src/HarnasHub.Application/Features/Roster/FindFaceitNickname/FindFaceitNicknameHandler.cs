using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HarnasHub.Application.Features.Roster.FindFaceitNickname;

/// <summary>Handles <see cref="FindFaceitNicknameQuery"/>.</summary>
public class FindFaceitNicknameHandler(
	IApplicationDbContext dbContext,
	IFaceitClient faceitClient,
	ILogger<FindFaceitNicknameHandler> logger)
	: IRequestHandler<FindFaceitNicknameQuery, ErrorOr<FaceitNicknameDto>>
{
	#region Public Methods

	public async Task<ErrorOr<FaceitNicknameDto>> Handle(FindFaceitNicknameQuery request, CancellationToken cancellationToken)
	{
		if (!faceitClient.IsConfigured)
		{
			return OpponentReportErrors.FaceitNotConfigured;
		}

		var user = await dbContext.Users.AsNoTracking()
			.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

		if (user is null)
		{
			return RosterErrors.UserNotFound;
		}

		if (user.SteamId64 is null)
		{
			return RosterErrors.NoSteamAccount;
		}

		try
		{
			var player = await faceitClient.GetPlayerBySteamIdAsync(user.SteamId64, cancellationToken);

			return player is null ? RosterErrors.FaceitAccountNotFound : new FaceitNicknameDto(player.Nickname);
		}
		catch (HttpRequestException exception)
		{
			logger.LogWarning(exception, "Nie udało się wyszukać konta FACEIT użytkownika {UserId}", request.UserId);
			return OpponentReportErrors.FaceitUnavailable;
		}
	}

	#endregion
}
