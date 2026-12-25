#region Usings

using System.Linq.Expressions;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Shared;

/// <summary>Reads the cached FACEIT games that can matter to one opponent, instead of the whole history window.</summary>
public static class FaceitMatchQueries
{
	#region Public Methods

	/// <summary>Loads the games since <paramref name="since"/> played by the FACEIT team or by any of <paramref name="playerIds"/>,
	/// then adds the games of the season lineup members those reveal.</summary>
	public static async Task<List<FaceitMatch>> LoadRelevantAsync(
		IApplicationDbContext dbContext,
		DateTime since,
		string? faceitTeamId,
		IReadOnlyCollection<string> playerIds,
		IReadOnlySet<string> roster,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var seed = playerIds.Distinct().ToList();
		var window = dbContext.FaceitMatches.AsNoTracking().Where(m => m.PlayedAtUtc >= since);
		var matches = await window.Where(PlayedBy(faceitTeamId, seed)).ToListAsync(cancellationToken);

		var others = OpponentTeamGames.Select(matches, faceitTeamId, roster, nowUtc).Lineup.ActiveIds.Except(seed).ToList();
		if (others.Count == 0)
		{
			return matches;
		}

		var loadedIds = matches.Select(m => m.Id).ToList();
		matches.AddRange(await window
			.Where(m => !loadedIds.Contains(m.Id))
			.Where(PlayedBy(null, others))
			.ToListAsync(cancellationToken));
		return matches;
	}

	#endregion

	#region Private Methods

	/// <summary>"The team or one of the players took part", written as one <c>Contains</c> per player: that form is
	/// translated by every provider, unlike a nested <c>Any</c> over the column.</summary>
	private static Expression<Func<FaceitMatch, bool>> PlayedBy(string? faceitTeamId, IReadOnlyCollection<string> playerIds)
	{
		Expression<Func<FaceitMatch, bool>> filter = faceitTeamId is null
			? m => false
			: m => m.Team1FactionId == faceitTeamId || m.Team2FactionId == faceitTeamId;

		foreach (var id in playerIds)
		{
			Expression<Func<FaceitMatch, bool>> player = m => m.Team1PlayerIds.Contains(id) || m.Team2PlayerIds.Contains(id);
			var body = new ParameterSwap(player.Parameters[0], filter.Parameters[0]).Visit(player.Body);
			filter = Expression.Lambda<Func<FaceitMatch, bool>>(Expression.OrElse(filter.Body, body), filter.Parameters);
		}

		return filter;
	}

	#endregion

	#region Nested Types

	/// <summary>Rebinds a lambda body to another lambda's parameter so two predicates can be joined.</summary>
	private sealed class ParameterSwap(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
	{
		protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
	}

	#endregion
}
