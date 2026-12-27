#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Agenda.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Agenda.SetEventAgenda;

/// <summary>Handles <see cref="SetEventAgendaCommand"/>: replaces every point in one save.</summary>
public class SetEventAgendaHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<SetEventAgendaCommand, ErrorOr<List<AgendaItemDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<AgendaItemDto>>> Handle(SetEventAgendaCommand request, CancellationToken cancellationToken)
	{
		if (!await dbContext.Events.AnyAsync(e => e.Id == request.EventId, cancellationToken))
		{
			return AgendaErrors.EventNotFound;
		}

		var items = request.Items.Select((input, index) => new TrainingAgendaItem
		{
			Id = Guid.NewGuid(),
			EventId = request.EventId,
			Order = index + 1,
			Kind = input.Kind,
			Title = input.Title.Trim(),
			TargetId = input.Kind == AgendaItemKind.Text ? null : input.TargetId,
			RoundNumber = input.Kind == AgendaItemKind.Round ? input.RoundNumber : null,
			IsDone = input.IsDone
		}).ToList();

		dbContext.TrainingAgendaItems.RemoveRange(
			await dbContext.TrainingAgendaItems.Where(i => i.EventId == request.EventId).ToListAsync(cancellationToken));
		dbContext.TrainingAgendaItems.AddRange(items);

		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("agenda", cancellationToken);

		return items.Select(AgendaItemDto.From).ToList();
	}

	#endregion
}
