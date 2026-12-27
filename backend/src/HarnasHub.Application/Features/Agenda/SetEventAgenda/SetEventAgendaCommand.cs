using ErrorOr;
using HarnasHub.Application.Features.Agenda.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Agenda.SetEventAgenda;

/// <summary>One point as sent by the editor; <paramref name="IsDone"/> keeps the tick of a point that stays.</summary>
public record AgendaItemInput(AgendaItemKind Kind, string Title, Guid? TargetId, int? RoundNumber, bool IsDone);

/// <summary>Replaces an event's whole agenda; list order is display order. Coach/Manager only — enforced at the endpoint.</summary>
public record SetEventAgendaCommand(Guid EventId, List<AgendaItemInput> Items) : IRequest<ErrorOr<List<AgendaItemDto>>>;
