using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Agenda.GetEventAgenda;
using HarnasHub.Application.Features.Agenda.SetAgendaItemDone;
using HarnasHub.Application.Features.Agenda.SetEventAgenda;
using MediatR;

namespace HarnasHub.Api.Endpoints.Agenda;

/// <summary>Training agenda endpoints under /api/agendas/{eventId}.</summary>
public class AgendaEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/agendas").WithTags("Agenda").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/{eventId:guid}", async (Guid eventId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetEventAgendaQuery(eventId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPut("/{eventId:guid}", async (Guid eventId, SetEventAgendaRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetEventAgendaCommand(eventId, request.Items), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapPut("/{eventId:guid}/items/{itemId:guid}/done", async (
			Guid eventId,
			Guid itemId,
			SetAgendaItemDoneRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetAgendaItemDoneCommand(eventId, itemId, request.IsDone), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));
	}

	#endregion
}

/// <summary>Request body for PUT /api/agendas/{eventId} — the full agenda; list order is display order.</summary>
public record SetEventAgendaRequest(List<AgendaItemInput> Items);

/// <summary>Request body for PUT /api/agendas/{eventId}/items/{itemId}/done.</summary>
public record SetAgendaItemDoneRequest(bool IsDone);
