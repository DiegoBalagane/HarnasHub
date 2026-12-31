#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.GetMyTacticTasks;

/// <summary>Handles <see cref="GetMyTacticTasksQuery"/>.</summary>
public class GetMyTacticTasksHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetMyTacticTasksQuery, ErrorOr<List<MyTacticTaskDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<MyTacticTaskDto>>> Handle(GetMyTacticTasksQuery request, CancellationToken cancellationToken)
	{
		var userId = currentUser.UserId;
		var roles = await MyRolesReader.ReadAsync(dbContext, userId, cancellationToken);

		var tactics = await dbContext.Tactics.AsNoTracking()
			.Where(t => request.MapName == null || t.MapName == request.MapName)
			.Where(t => t.Players.Any(p => p.AssignedUserId == userId || p.AssignedRole != null)
				|| t.Steps.Any(s => s.Points.Any(p => p.AssignedUserId == userId || p.AssignedRole != null)))
			.ToListAsync(cancellationToken);
		var tacticIds = tactics.Select(t => t.Id).ToList();

		var players = (await dbContext.TacticPlayers.AsNoTracking()
				.Where(p => tacticIds.Contains(p.TacticId))
				.ToListAsync(cancellationToken))
			.Where(p => MyRolesReader.IsMine(p.AssignedUserId, p.AssignedRole, userId, roles))
			.OrderBy(p => p.Slot)
			.ToLookup(p => p.TacticId);
		var steps = await dbContext.TacticSteps.AsNoTracking()
			.Where(s => tacticIds.Contains(s.TacticId))
			.ToListAsync(cancellationToken);
		var stepIds = steps.Select(s => s.Id).ToList();
		var throws = (await dbContext.TacticThrows.AsNoTracking()
				.Where(t => stepIds.Contains(t.StepId) && t.Slot != null)
				.ToListAsync(cancellationToken))
			.ToLookup(t => t.StepId);
		var positions = (await dbContext.TacticStepPositions.AsNoTracking()
				.Where(p => stepIds.Contains(p.StepId) && (p.IsRotation || p.Note != null))
				.ToListAsync(cancellationToken))
			.ToLookup(p => p.StepId);
		var points = (await dbContext.TacticPoints.AsNoTracking()
				.Where(p => stepIds.Contains(p.StepId))
				.ToListAsync(cancellationToken))
			.Where(p => MyRolesReader.IsMine(p.AssignedUserId, p.AssignedRole, userId, roles))
			.ToLookup(p => p.StepId);
		var stepsByTactic = steps.OrderBy(s => s.Order).ToLookup(s => s.TacticId);

		var nadeIds = throws.SelectMany(g => g).Select(t => t.NadeEntryId)
			.Concat(points.SelectMany(g => g).Select(p => p.NadeEntryId))
			.OfType<Guid>()
			.Distinct()
			.ToList();
		var nadeTitles = await dbContext.NadeEntries
			.Where(n => nadeIds.Contains(n.Id))
			.ToDictionaryAsync(n => n.Id, n => n.Title, cancellationToken);
		string? NadeTitle(Guid? id) => id is { } nadeId ? nadeTitles.GetValueOrDefault(nadeId) : null;

		var tasks = new List<MyTacticTaskDto>();
		foreach (var tactic in tactics.OrderBy(t => t.MapName.ToString()).ThenBy(t => t.Name).ThenBy(t => t.Id))
		{
			var mine = players[tactic.Id].ToDictionary(p => p.Slot);

			MyTacticTaskDto Row(MyTacticTaskKind kind, string? label, TacticStep? step, int? second, string? description, Guid? nadeId) =>
				new(
					tactic.Id, tactic.Name, tactic.MapName.ToString(), tactic.Side.ToString(), label,
					step is null ? null : step.Order + 1, step?.Title, second, kind, description, NadeTitle(nadeId),
					tactic.Economy.ToString(), nadeId);

			tasks.AddRange(mine.Values.Select(p => Row(MyTacticTaskKind.Player, p.Label, null, null, p.Task, null)));

			foreach (var step in stepsByTactic[tactic.Id])
			{
				tasks.AddRange(throws[step.Id]
					.Where(t => mine.ContainsKey(t.Slot!.Value))
					.OrderBy(t => t.Order)
					.Select(t => Row(
						MyTacticTaskKind.Throw, mine[t.Slot!.Value].Label, step,
						t.Second is { } second ? (int)second : step.Second, t.Purpose, t.NadeEntryId)));
				tasks.AddRange(positions[step.Id]
					.Where(p => mine.ContainsKey(p.Slot))
					.OrderBy(p => p.Slot)
					.Select(p => Row(MyTacticTaskKind.Position, mine[p.Slot].Label, step, step.Second, p.Note, null)));
				tasks.AddRange(points[step.Id]
					.OrderBy(p => p.Order)
					.Select(p => Row(MyTacticTaskKind.Point, null, step, step.Second, p.Description, p.NadeEntryId)));
			}
		}

		return tasks;
	}

	#endregion
}
