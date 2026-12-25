#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.FindOpponentPlayersOnFaceit;

/// <summary>Handles <see cref="FindOpponentPlayersOnFaceitCommand"/>: the SteamIDs come from the demos (never from the
/// client), found accounts are cached, and nothing is linked to the opponent.</summary>
public class FindOpponentPlayersOnFaceitHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IFaceitClient faceitClient,
	ILogger<FindOpponentPlayersOnFaceitHandler> logger)
	: IRequestHandler<FindOpponentPlayersOnFaceitCommand, ErrorOr<OpponentFaceitLookupDto>>
{
	#region Public Fields

	/// <summary>Most players looked up in one request, those with the most rounds first.</summary>
	public const int MaxPlayers = 30;

	/// <summary>A found account.</summary>
	public const string Found = "Found";

	/// <summary>No FACEIT account is linked to the SteamID.</summary>
	public const string NotFound = "NotFound";

	/// <summary>FACEIT could not be asked.</summary>
	public const string Failed = "Failed";

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<OpponentFaceitLookupDto>> Handle(FindOpponentPlayersOnFaceitCommand request, CancellationToken cancellationToken)
	{
		if (!faceitClient.IsConfigured)
		{
			return OpponentReportErrors.FaceitNotConfigured;
		}

		var steamIds = await PlayerIdsAsync(OpponentNames.ToKey(request.OpponentName), cancellationToken);
		var cached = await LoadCachedAsync(steamIds, cancellationToken);
		var now = DateTime.UtcNow;
		var accounts = new List<OpponentFaceitAccountDto>();
		var complete = true;

		foreach (var steamId in steamIds)
		{
			if (cached.TryGetValue(steamId, out var known) && known.UpdatedAtUtc >= now - FaceitSync.ProfileMaxAge)
			{
				accounts.Add(new(steamId, Found, known.Nickname, known.Elo, known.SkillLevel));
				continue;
			}

			if (!complete)
			{
				accounts.Add(new(steamId, Failed, null, null, null));
				continue;
			}

			try
			{
				var info = await faceitClient.GetPlayerBySteamIdAsync(steamId, cancellationToken);
				if (info is null)
				{
					accounts.Add(new(steamId, NotFound, null, null, null));
					continue;
				}

				// The SteamID asked for is what ties the cached profile to the demo player.
				await FaceitSync.UpsertPlayerAsync(
					dbContext, info.PlayerId, info.Nickname, steamId, info.Elo, info.SkillLevel, now, cancellationToken);
				await dbContext.SaveChangesAsync(cancellationToken);
				accounts.Add(new(steamId, Found, info.Nickname, info.Elo, info.SkillLevel));
			}
			catch (Exception ex) when (ex is HttpRequestException or TimeoutException
				|| (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
			{
				logger.LogWarning(ex, "Nie udało się wyszukać graczy przeciwnika na FACEIT");
				complete = false;
				accounts.Add(new(steamId, Failed, null, null, null));
			}
		}

		return new OpponentFaceitLookupDto(accounts, complete);
	}

	#endregion

	#region Private Methods

	private async Task<List<string>> PlayerIdsAsync(string opponentKey, CancellationToken cancellationToken)
	{
		var set = await OpponentDemoFactsSource.LoadAsync(dbContext, fileStorage, logger, opponentKey, cancellationToken);
		var ours = await MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken);

		return OpponentDemoPlayersBuilder.Build(set.Included, ours, new Dictionary<long, FaceitPlayerDto>())
			.Take(MaxPlayers)
			.Select(p => p.SteamId64)
			.ToList();
	}

	private async Task<Dictionary<string, FaceitPlayer>> LoadCachedAsync(List<string> steamIds, CancellationToken cancellationToken)
	{
		var rows = await dbContext.FaceitPlayers.AsNoTracking()
			.Where(p => p.SteamId64 != null && steamIds.Contains(p.SteamId64))
			.OrderByDescending(p => p.UpdatedAtUtc)
			.ToListAsync(cancellationToken);

		return rows.GroupBy(p => p.SteamId64!).ToDictionary(g => g.Key, g => g.First());
	}

	#endregion
}
