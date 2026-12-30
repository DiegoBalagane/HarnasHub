#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared.Matching;

/// <summary>Loads a map's tactics as matching targets and folds matched rounds into per-tactic effectiveness.</summary>
public static class TacticEffectivenessAggregator
{
	#region Constants

	private const float LatestThrowSecond = 40f;
	private const int FirstPositionSecond = 10;
	private const int LatestPositionSecond = 25;
	private const int MinTargets = 3;

	#endregion

	#region Public Methods

	/// <summary>Every tactic of <paramref name="map"/> reduced to what matching can see in a round: its early throws, the
	/// spots of one early step and its points. A grenade target linked to a library nade is typed by that nade (untyped when
	/// the nade was since deleted). A tactic without points and with fewer than <see cref="MinTargets"/> targets gets none,
	/// so it is never matched.</summary>
	public static async Task<List<TacticTarget>> LoadTargetsAsync(IApplicationDbContext dbContext, MapName map, CancellationToken cancellationToken)
	{
		var tactics = await dbContext.Tactics.AsNoTracking()
			.Where(t => t.MapName == map)
			.Select(t => new { t.Id, t.Name, t.Side })
			.ToListAsync(cancellationToken);
		var tacticIds = tactics.Select(t => t.Id).ToList();

		var steps = await dbContext.TacticSteps.AsNoTracking()
			.Where(s => tacticIds.Contains(s.TacticId))
			.Select(s => new { s.Id, s.TacticId, s.Order, s.Second })
			.ToListAsync(cancellationToken);
		var stepIds = steps.Select(s => s.Id).ToList();

		var throws = (await dbContext.TacticThrows.AsNoTracking()
				.Where(t => stepIds.Contains(t.StepId) && t.Second != null && t.Second <= LatestThrowSecond)
				.ToListAsync(cancellationToken))
			.ToLookup(t => t.StepId);
		var positionStepIds = steps
			.Where(s => s.Second is >= FirstPositionSecond and <= LatestPositionSecond)
			.GroupBy(s => s.TacticId)
			.Select(g => g.OrderByDescending(s => s.Second).ThenByDescending(s => s.Order).First().Id)
			.ToList();
		var positions = (await dbContext.TacticStepPositions.AsNoTracking()
				.Where(p => positionStepIds.Contains(p.StepId))
				.Select(p => new { p.StepId, p.X, p.Y })
				.ToListAsync(cancellationToken))
			.ToLookup(p => p.StepId);
		var points = (await dbContext.TacticPoints.AsNoTracking()
				.Where(p => stepIds.Contains(p.StepId))
				.Select(p => new { p.StepId, p.X, p.Y, p.NadeEntryId })
				.ToListAsync(cancellationToken))
			.ToLookup(p => p.StepId);

		var nadeIds = points.SelectMany(g => g).Where(p => p.NadeEntryId != null).Select(p => p.NadeEntryId!.Value).Distinct().ToList();
		var nadeTypes = await dbContext.NadeEntries.AsNoTracking()
			.Where(n => nadeIds.Contains(n.Id))
			.ToDictionaryAsync(n => n.Id, n => n.Type, cancellationToken);
		var stepsByTactic = steps.OrderBy(s => s.Order).ToLookup(s => s.TacticId);

		return tactics
			.Select(t =>
			{
				var targets = new List<TacticTargetPoint>();
				var hasPoints = false;

				foreach (var step in stepsByTactic[t.Id])
				{
					targets.AddRange(throws[step.Id]
						.OrderBy(g => g.Order)
						.Select(g => new TacticTargetPoint(g.LandX, g.LandY, true, g.Type)));
					// Everyone starts at a spawn, so a spot there would fit every round.
					targets.AddRange(positions[step.Id]
						.Where(p => !IsSpawn(map, p.X, p.Y))
						.Select(p => new TacticTargetPoint(p.X, p.Y, false, null)));

					foreach (var p in points[step.Id])
					{
						hasPoints = true;
						targets.Add(new TacticTargetPoint(
							p.X,
							p.Y,
							p.NadeEntryId is not null,
							p.NadeEntryId is { } nadeId && nadeTypes.TryGetValue(nadeId, out var type) ? type : null));
					}
				}

				return new TacticTarget(t.Id, t.Name, t.Side, hasPoints || targets.Count >= MinTargets ? targets : []);
			})
			.ToList();
	}

	/// <summary>Matches every analysed match's rounds and counts, per tactic, rounds played/won and matches it showed up in;
	/// every tactic is listed, unplayed ones with zeros.</summary>
	public static TacticEffectivenessReportDto Aggregate(
		MapName map,
		bool mapCalibrated,
		IReadOnlyList<IReadOnlyList<RoundSignature>> matches,
		IReadOnlyList<TacticTarget> tactics,
		int matchesSkipped)
	{
		var played = tactics.ToDictionary(t => t.TacticId, _ => (Rounds: 0, Won: 0, Matches: 0));
		var roundsAnalyzed = 0;
		var roundsMatched = 0;

		foreach (var match in matches)
		{
			roundsAnalyzed += match.Count;
			var matched = TacticMatcher.MatchAll(match, tactics);
			roundsMatched += matched.Count;

			foreach (var group in matched.GroupBy(m => m.TacticId))
			{
				var current = played[group.Key];
				played[group.Key] = (current.Rounds + group.Count(), current.Won + group.Count(m => m.WeWon == true), current.Matches + 1);
			}
		}

		var items = tactics
			.Select(t => new TacticEffectivenessDto(t.TacticId, t.Name, t.Side, played[t.TacticId].Rounds, played[t.TacticId].Won, played[t.TacticId].Matches))
			.OrderBy(t => t.Side).ThenByDescending(t => t.RoundsPlayed).ThenBy(t => t.Name)
			.ToList();

		return new TacticEffectivenessReportDto(map, mapCalibrated, matches.Count, matchesSkipped, roundsAnalyzed, roundsMatched, items);
	}

	#endregion

	#region Private Methods

	private static bool IsSpawn(MapName map, float x, float y) =>
		MapZones.FindOnImage(map, x, y)?.Kind is MapZoneKind.TSpawn or MapZoneKind.CTSpawn;

	#endregion
}
