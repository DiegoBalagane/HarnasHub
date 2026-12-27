using ErrorOr;
using HarnasHub.Application.Features.Agenda.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Agenda.GetEventAgenda;

/// <summary>The agenda of one event, in order.</summary>
public record GetEventAgendaQuery(Guid EventId) : IRequest<ErrorOr<List<AgendaItemDto>>>;
