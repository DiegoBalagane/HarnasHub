using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Stats.GetTeamTrend;

/// <summary>Handles <see cref="GetTeamTrendQuery"/> by folding match results into a running win-rate series.</summary>
public class GetTeamTrendHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetTeamTrendQuery, ErrorOr<List<TeamTrendPointDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<TeamTrendPointDto>>> Handle(GetTeamTrendQuery request, CancellationToken cancellationToken)
	{
		// The running totals need the whole history; the games older than the returned window are only counted.
		var ordered = dbContext.MatchResults.OrderBy(m => m.PlayedAtUtc).ThenBy(m => m.Id);
		var skipped = Math.Max(0, await dbContext.MatchResults.CountAsync(cancellationToken) - ListLimits.Results);
		var before = skipped == 0
			? null
			: await ordered.Take(skipped)
				.GroupBy(_ => 1)
				.Select(g => new
				{
					Wins = g.Count(m => m.OurScore > m.OpponentScore),
					Losses = g.Count(m => m.OurScore < m.OpponentScore),
					Draws = g.Count(m => m.OurScore == m.OpponentScore)
				})
				.FirstOrDefaultAsync(cancellationToken);

		var matches = await ordered
			.Skip(skipped)
			.Select(m => new { m.PlayedAtUtc, Won = m.OurScore > m.OpponentScore, Draw = m.OurScore == m.OpponentScore })
			.ToListAsync(cancellationToken);

		var points = new List<TeamTrendPointDto>(matches.Count);
		var wins = before?.Wins ?? 0;
		var losses = before?.Losses ?? 0;
		var draws = before?.Draws ?? 0;

		// A draw (e.g. a 12:12 scrim) is its own outcome worth half a win — counting it as a loss made the trend look worse than reality.
		foreach (var match in matches)
		{
			if (match.Won)
			{
				wins++;
			}
			else if (match.Draw)
			{
				draws++;
			}
			else
			{
				losses++;
			}

			var winRate = (wins + draws / 2.0) / (wins + losses + draws) * 100;
			points.Add(new TeamTrendPointDto(match.PlayedAtUtc, match.Won, wins, losses, winRate, match.Draw, draws));
		}

		return points;
	}

	#endregion
}
