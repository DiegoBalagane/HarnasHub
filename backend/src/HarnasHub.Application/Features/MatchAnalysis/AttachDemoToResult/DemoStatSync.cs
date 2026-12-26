#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Stats.Shared;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.AttachDemoToResult;

/// <summary>Brings a match's stat rows in line with the demo just attached to it.</summary>
public static class DemoStatSync
{
	#region Public Methods

	/// <summary>Rewrites demo-imported rows, adds one for every player of our team without a row, and removes imported
	/// rows of players the demo doesn't have. Hand-entered rows (no KAST) are never touched. The caller saves.
	/// Returns how many rows were added or rewritten.</summary>
	public static async Task<int> ApplyAsync(
		IApplicationDbContext dbContext,
		Guid matchResultId,
		DemoParseResult stats,
		IReadOnlyCollection<long> ourTeamSteamIds,
		CancellationToken cancellationToken)
	{
		var ourPlayers = stats.Players.Where(p => ourTeamSteamIds.Contains(p.SteamId64)).ToList();
		if (ourPlayers.Count == 0 || stats.RoundsPlayed <= 0)
		{
			return 0;
		}

		var rows = await dbContext.PlayerMatchStats.Where(s => s.MatchResultId == matchResultId).ToListAsync(cancellationToken);
		var steamIds = ourPlayers.Select(p => p.SteamId64.ToString()).ToList();
		var rowUserIds = rows.Where(r => r.UserId != null).Select(r => r.UserId!.Value).ToList();
		var users = await dbContext.Users.AsNoTracking()
			.Where(u => u.SteamId64 != null && (steamIds.Contains(u.SteamId64) || rowUserIds.Contains(u.Id)))
			.Select(u => new { u.Id, u.SteamId64 })
			.ToListAsync(cancellationToken);
		var steamIdByUserId = users
			.Where(u => long.TryParse(u.SteamId64, out _))
			.ToDictionary(u => u.Id, u => long.Parse(u.SteamId64!));
		var userIdBySteamId = steamIdByUserId.GroupBy(p => p.Value).ToDictionary(g => g.Key, g => g.First().Key);

		var covered = new HashSet<long>();
		var written = 0;
		foreach (var row in rows)
		{
			var player = DeathPositionRefresher.FindPlayer(row, steamIdByUserId, ourPlayers);
			if (row.KastPercentage is null)
			{
				if (player is not null)
				{
					covered.Add(player.SteamId64);
				}

				continue;
			}

			if (player is null || !covered.Add(player.SteamId64))
			{
				dbContext.PlayerMatchStats.Remove(row);
				continue;
			}

			Fill(row, player, stats.RoundsPlayed);
			written++;
		}

		foreach (var player in ourPlayers.Where(p => !covered.Contains(p.SteamId64)))
		{
			var userId = userIdBySteamId.TryGetValue(player.SteamId64, out var id) ? id : (Guid?)null;
			var row = new PlayerMatchStat
			{
				Id = Guid.NewGuid(),
				MatchResultId = matchResultId,
				UserId = userId,
				DemoPlayerName = userId is null ? player.PlayerName : null,
				CreatedAtUtc = DateTime.UtcNow
			};
			Fill(row, player, stats.RoundsPlayed);
			dbContext.PlayerMatchStats.Add(row);
			written++;
		}

		return written;
	}

	#endregion

	#region Private Methods

	private static void Fill(PlayerMatchStat row, DemoPlayerStats player, int roundsPlayed)
	{
		DemoStatWriter.WriteNumbers(row, player, PlayerStatCalculator.Compute(player, roundsPlayed));
		row.DeathPositionsJson = DemoStatWriter.DeathPositionsJson(
			player.DeathPositions.Select(d => new DeathPositionDto(d.X, d.Y, d.Side.ToString())));
	}

	#endregion
}
