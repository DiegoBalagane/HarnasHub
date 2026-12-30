#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>Loads a tactic's players and steps. Each table is read on its own: one query with several includes would
/// multiply the rows.</summary>
public static class TacticContentReader
{
	#region Public Methods

	public static async Task<TacticDetailDto> ReadAsync(
		IApplicationDbContext dbContext, Tactic tactic, Guid userId, CancellationToken cancellationToken)
	{
		var players = await dbContext.TacticPlayers.AsNoTracking()
			.Where(p => p.TacticId == tactic.Id)
			.OrderBy(p => p.Slot)
			.ToListAsync(cancellationToken);
		var steps = await dbContext.TacticSteps.AsNoTracking()
			.Where(s => s.TacticId == tactic.Id)
			.OrderBy(s => s.Order)
			.ToListAsync(cancellationToken);
		var stepIds = steps.Select(s => s.Id).ToList();

		var positions = (await dbContext.TacticStepPositions.AsNoTracking()
				.Where(p => stepIds.Contains(p.StepId))
				.OrderBy(p => p.Slot)
				.ToListAsync(cancellationToken))
			.ToLookup(p => p.StepId);
		var throws = (await dbContext.TacticThrows.AsNoTracking()
				.Where(t => stepIds.Contains(t.StepId))
				.OrderBy(t => t.Order)
				.ToListAsync(cancellationToken))
			.ToLookup(t => t.StepId);
		var points = (await dbContext.TacticPoints.AsNoTracking()
				.Where(p => stepIds.Contains(p.StepId))
				.OrderBy(p => p.Order)
				.ToListAsync(cancellationToken))
			.ToLookup(p => p.StepId);

		var roles = await MyRolesReader.ReadAsync(dbContext, userId, cancellationToken);

		return new TacticDetailDto(
			tactic.Id,
			tactic.MapName,
			tactic.Side,
			tactic.Name,
			tactic.Economy.ToString(),
			tactic.Note,
			tactic.CreatedByUserId,
			players
				.Select(p => new TacticPlayerDto(p.Slot, p.Label, p.Task, p.AssignedUserId, p.AssignedRole))
				.ToList(),
			steps
				.Select(s => new TacticStepDto(
					s.Phase,
					s.Second,
					s.Title,
					s.Description,
					s.BombX,
					s.BombY,
					positions[s.Id]
						.Select(p => new TacticStepPositionDto(p.Slot, p.X, p.Y, p.Path, p.IsRotation, p.Note))
						.ToList(),
					throws[s.Id].Select(ToDto).ToList(),
					points[s.Id]
						.Select(p => new TacticPointDto(p.X, p.Y, p.Description, p.NadeEntryId, p.AssignedUserId, p.AssignedRole))
						.ToList()))
				.ToList(),
			players
				.Where(p => MyRolesReader.IsMine(p.AssignedUserId, p.AssignedRole, userId, roles))
				.Select(p => p.Slot)
				.ToList());
	}

	#endregion

	#region Private Methods

	private static TacticThrowDto ToDto(TacticThrow t) =>
		new(
			t.Slot, t.Type, t.ThrowX, t.ThrowY, t.LandX, t.LandY, t.Second, t.Purpose, t.NadeEntryId,
			t.Lineup is { } l
				? new TacticThrowLineupDto(l.X, l.Y, l.Z, l.Pitch, l.Yaw, l.Movement, l.Crouched, l.ApproachX, l.ApproachY)
				: null);

	#endregion
}
