using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ReadReceipts.Shared;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Tactics.UpdateTactic;

/// <summary>Handles <see cref="UpdateTacticCommand"/>: players are updated in place, steps are replaced as a whole.</summary>
public class UpdateTacticHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<UpdateTacticCommand, ErrorOr<TacticDetailDto>>
{
	#region Public Methods

	public async Task<ErrorOr<TacticDetailDto>> Handle(UpdateTacticCommand request, CancellationToken cancellationToken)
	{
		var tactic = await dbContext.Tactics.FirstOrDefaultAsync(t => t.Id == request.TacticId, cancellationToken);

		if (tactic is null)
		{
			return TacticErrors.NotFound;
		}

		if (await CheckNewAssigneesAsync(request, cancellationToken) is { } refused)
		{
			return refused;
		}

		tactic.Name = request.Name;
		tactic.Economy = request.Economy;
		tactic.Note = request.Note;

		await UpdatePlayersAsync(tactic.Id, request.Players, cancellationToken);
		await RemoveStepsAsync(tactic.Id, cancellationToken);
		// The editor sends the full content on every save. The new rows are added through the DbSet — adding via a
		// navigation collection would leave EF unable to tell these explicitly-keyed entities apart from already-persisted
		// ones, and it would mark them Modified instead of Added.
		dbContext.TacticSteps.AddRange(TacticContentFactory.ToSteps(tactic.Id, request.Steps));
		// A changed tactic has to be read again.
		await ReadReceiptRemoval.StageAsync(dbContext, ReadReceiptKind.Tactic, [tactic.Id], cancellationToken);

		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("tactics", cancellationToken);

		return await TacticContentReader.ReadAsync(dbContext, tactic, currentUser.UserId, cancellationToken);
	}

	#endregion

	#region Private Methods

	/// <summary>A slot keeps whoever it already had and notes keep whoever any note was for; the rest is new.</summary>
	private async Task<Error?> CheckNewAssigneesAsync(UpdateTacticCommand request, CancellationToken cancellationToken)
	{
		var slots = await dbContext.TacticPlayers.AsNoTracking()
			.Where(p => p.TacticId == request.TacticId)
			.ToDictionaryAsync(p => p.Slot, p => p.AssignedUserId, cancellationToken);
		var notes = await dbContext.TacticSteps.AsNoTracking()
			.Where(s => s.TacticId == request.TacticId)
			.SelectMany(s => s.Points)
			.Select(p => p.AssignedUserId)
			.ToListAsync(cancellationToken);

		var added = request.Players
			.Where(p => slots.GetValueOrDefault(p.Slot) != p.AssignedUserId)
			.Select(p => p.AssignedUserId)
			.Concat(request.Steps.SelectMany(s => s.Points).Select(p => p.AssignedUserId).Except(notes));

		return await TacticAssigneeRules.CheckNewAsync(dbContext, added, cancellationToken);
	}

	private async Task UpdatePlayersAsync(Guid tacticId, List<TacticPlayerDto> players, CancellationToken cancellationToken)
	{
		var stored = await dbContext.TacticPlayers
			.Where(p => p.TacticId == tacticId)
			.ToDictionaryAsync(p => p.Slot, cancellationToken);

		foreach (var player in players)
		{
			if (stored.TryGetValue(player.Slot, out var existing))
			{
				TacticContentFactory.Apply(existing, player);
			}
			else
			{
				dbContext.TacticPlayers.Add(TacticContentFactory.ToPlayer(tacticId, player));
			}
		}
	}

	private async Task RemoveStepsAsync(Guid tacticId, CancellationToken cancellationToken)
	{
		var steps = await dbContext.TacticSteps.Where(s => s.TacticId == tacticId).ToListAsync(cancellationToken);
		var stepIds = steps.Select(s => s.Id).ToList();

		dbContext.TacticStepPositions.RemoveRange(
			await dbContext.TacticStepPositions.Where(p => stepIds.Contains(p.StepId)).ToListAsync(cancellationToken));
		dbContext.TacticThrows.RemoveRange(
			await dbContext.TacticThrows.Where(t => stepIds.Contains(t.StepId)).ToListAsync(cancellationToken));
		dbContext.TacticPoints.RemoveRange(
			await dbContext.TacticPoints.Where(p => stepIds.Contains(p.StepId)).ToListAsync(cancellationToken));
		dbContext.TacticSteps.RemoveRange(steps);
	}

	#endregion
}
