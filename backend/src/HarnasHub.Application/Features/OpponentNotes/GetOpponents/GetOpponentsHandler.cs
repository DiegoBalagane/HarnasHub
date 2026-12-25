using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.OpponentNotes.GetOpponents;

/// <summary>Handles <see cref="GetOpponentsQuery"/> by merging opponent names from notes, results and events, grouped by <see cref="OpponentNames.ToKey"/>.</summary>
public class GetOpponentsHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetOpponentsQuery, ErrorOr<List<OpponentSummaryDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<OpponentSummaryDto>>> Handle(GetOpponentsQuery request, CancellationToken cancellationToken)
	{
		var now = DateTime.UtcNow;

		// One row per spelling, counted by the database: the list never needs the individual notes, matches or events.
		var notes = await dbContext.OpponentNotes
			.GroupBy(n => n.OpponentName)
			.Select(g => new { Name = g.Key, Count = g.Count(), At = g.Max(n => n.CreatedAtUtc) })
			.ToListAsync(cancellationToken);

		var matches = await dbContext.MatchResults
			.GroupBy(m => m.Opponent)
			.Select(g => new
			{
				Name = g.Key,
				Wins = g.Count(m => m.OurScore > m.OpponentScore),
				Losses = g.Count(m => m.OurScore < m.OpponentScore),
				Draws = g.Count(m => m.OurScore == m.OpponentScore),
				At = g.Max(m => m.PlayedAtUtc)
			})
			.ToListAsync(cancellationToken);

		var events = await dbContext.Events
			.Where(e => e.Opponent != null)
			.GroupBy(e => e.Opponent!)
			.Select(g => new { Name = g.Key, At = g.Max(e => e.StartsAtUtc) })
			.ToListAsync(cancellationToken);

		var upcoming = await dbContext.Events
			.Where(e => e.Opponent != null && e.StartsAtUtc >= now)
			.GroupBy(e => e.Opponent!)
			.Select(g => new { Name = g.Key, At = g.Min(e => e.StartsAtUtc) })
			.ToDictionaryAsync(x => x.Name, x => x.At, cancellationToken);

		var mentions = notes.Select(n => new OpponentMention(n.Name, n.At, Notes: n.Count))
			.Concat(matches.Select(m => new OpponentMention(m.Name, m.At, Wins: m.Wins, Losses: m.Losses, Draws: m.Draws, PlayedAt: m.At)))
			.Concat(events.Select(e => new OpponentMention(
				e.Name, e.At, NextEventAt: upcoming.TryGetValue(e.Name, out var next) ? next : null)))
			.Where(m => !string.IsNullOrWhiteSpace(m.Name));

		var hidden = await dbContext.HiddenOpponents
			.Select(h => new { h.OpponentKey, h.DisplayName })
			.ToListAsync(cancellationToken);
		var hiddenKeys = hidden.Select(h => h.OpponentKey).ToHashSet();

		var summaries = mentions
			.GroupBy(m => OpponentNames.ToKey(m.Name))
			.Where(group => request.IncludeHidden || !hiddenKeys.Contains(group.Key))
			.Select(group => Summarize(group.ToList()) with { IsHidden = hiddenKeys.Contains(group.Key) })
			.ToList();

		// Opponents that exist only through scouting data (a FACEIT link or analysed demos) have no note/result/event yet.
		var listedKeys = summaries.Select(s => OpponentNames.ToKey(s.Name)).ToHashSet();
		var links = await dbContext.OpponentFaceitLinks
			.Select(l => new { l.OpponentKey, l.DisplayName })
			.ToListAsync(cancellationToken);
		var demoKeys = await dbContext.OpponentDemoAnalyses
			.Select(d => d.OpponentKey)
			.Distinct()
			.ToListAsync(cancellationToken);
		var linkNames = links.GroupBy(l => l.OpponentKey).ToDictionary(g => g.Key, g => g.First().DisplayName);

		foreach (var key in linkNames.Keys.Concat(demoKeys).Distinct())
		{
			if (listedKeys.Contains(key) || (!request.IncludeHidden && hiddenKeys.Contains(key)))
			{
				continue;
			}

			var name = linkNames.TryGetValue(key, out var linkName) && !string.IsNullOrWhiteSpace(linkName)
				? linkName.Trim()
				: hidden.FirstOrDefault(h => h.OpponentKey == key)?.DisplayName ?? key;
			summaries.Add(new OpponentSummaryDto(name, 0, 0, 0, 0, null, null, IsHidden: hiddenKeys.Contains(key)));
			listedKeys.Add(key);
		}

		if (request.IncludeHidden)
		{
			// A hidden opponent with no history left is still listed, so it can be restored.
			summaries.AddRange(hidden
				.Where(h => !listedKeys.Contains(h.OpponentKey))
				.Select(h => new OpponentSummaryDto(h.DisplayName, 0, 0, 0, 0, null, null, IsHidden: true)));
		}

		return summaries
			// Upcoming games first (soonest on top), then everyone else by most recent game played.
			.OrderBy(s => s.NextEventAtUtc ?? DateTime.MaxValue)
			.ThenByDescending(s => s.LastPlayedAtUtc ?? DateTime.MinValue)
			.ThenBy(s => s.Name)
			.ToList();
	}

	#endregion

	#region Private Methods

	/// <summary>Folds every spelling of one opponent into its summary row; the most recently used spelling becomes the display name.</summary>
	private static OpponentSummaryDto Summarize(List<OpponentMention> mentions) =>
		new(
			mentions.MaxBy(m => m.At)!.Name.Trim(),
			mentions.Sum(m => m.Notes),
			mentions.Sum(m => m.Wins),
			mentions.Sum(m => m.Losses),
			mentions.Sum(m => m.Draws),
			mentions.Max(m => m.PlayedAt),
			mentions.Min(m => m.NextEventAt));

	#endregion

	#region Nested Types

	/// <summary>What one source (notes, results or events) says about one spelling of an opponent name.</summary>
	private sealed record OpponentMention(
		string Name, DateTime At, int Notes = 0, int Wins = 0, int Losses = 0, int Draws = 0,
		DateTime? PlayedAt = null, DateTime? NextEventAt = null);

	#endregion
}
