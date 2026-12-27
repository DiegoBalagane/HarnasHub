#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Agenda.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Agenda.SetAgendaItemDone;

/// <summary>Handles <see cref="SetAgendaItemDoneCommand"/>.</summary>
public class SetAgendaItemDoneHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<SetAgendaItemDoneCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(SetAgendaItemDoneCommand request, CancellationToken cancellationToken)
	{
		var item = await dbContext.TrainingAgendaItems
			.FirstOrDefaultAsync(i => i.Id == request.ItemId && i.EventId == request.EventId, cancellationToken);

		if (item is null)
		{
			return AgendaErrors.ItemNotFound;
		}

		item.IsDone = request.IsDone;
		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("agenda", cancellationToken);

		return Result.Success;
	}

	#endregion
}
