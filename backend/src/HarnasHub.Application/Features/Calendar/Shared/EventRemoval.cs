#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ReadReceipts.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Calendar.Shared;

/// <summary>Removes events with the availability declarations, veto steps and game plans that nothing else references,
/// for one event or many in the same number of queries.</summary>
public static class EventRemoval
{
	#region Public Methods

	/// <summary>Marks the events and their dependents as removed; the caller saves.</summary>
	public static async Task StageAsync(
		IApplicationDbContext dbContext, IReadOnlyCollection<Event> events, CancellationToken cancellationToken)
	{
		if (events.Count == 0)
		{
			return;
		}

		var ids = events.Select(e => e.Id).ToList();
		dbContext.Availabilities.RemoveRange(
			await dbContext.Availabilities.Where(a => ids.Contains(a.EventId)).ToListAsync(cancellationToken));
		dbContext.EventVetoSteps.RemoveRange(
			await dbContext.EventVetoSteps.Where(s => ids.Contains(s.EventId)).ToListAsync(cancellationToken));
		dbContext.EventGamePlans.RemoveRange(
			await dbContext.EventGamePlans.Where(p => ids.Contains(p.EventId)).ToListAsync(cancellationToken));
		dbContext.EventGamePlanItems.RemoveRange(
			await dbContext.EventGamePlanItems.Where(i => ids.Contains(i.EventId)).ToListAsync(cancellationToken));
		dbContext.TrainingAgendaItems.RemoveRange(
			await dbContext.TrainingAgendaItems.Where(i => ids.Contains(i.EventId)).ToListAsync(cancellationToken));
		await ReadReceiptRemoval.StageAsync(dbContext, ReadReceiptKind.GamePlan, ids, cancellationToken);
		dbContext.Events.RemoveRange(events);
	}

	#endregion
}
