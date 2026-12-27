using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Agenda.SetAgendaItemDone;

/// <summary>Ticks or unticks one agenda point during the training. Coach/Manager only — enforced at the endpoint.</summary>
public record SetAgendaItemDoneCommand(Guid EventId, Guid ItemId, bool IsDone) : IRequest<ErrorOr<Success>>;
