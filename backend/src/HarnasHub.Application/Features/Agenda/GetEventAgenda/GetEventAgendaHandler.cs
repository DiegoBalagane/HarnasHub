#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Agenda.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Agenda.GetEventAgenda;

/// <summary>Handles <see cref="GetEventAgendaQuery"/>.</summary>
public class GetEventAgendaHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetEventAgendaQuery, ErrorOr<List<AgendaItemDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<AgendaItemDto>>> Handle(GetEventAgendaQuery request, CancellationToken cancellationToken)
	{
		var items = await dbContext.TrainingAgendaItems.AsNoTracking()
			.Where(i => i.EventId == request.EventId)
			.OrderBy(i => i.Order)
			.ToListAsync(cancellationToken);

		return items.Select(AgendaItemDto.From).ToList();
	}

	#endregion
}
