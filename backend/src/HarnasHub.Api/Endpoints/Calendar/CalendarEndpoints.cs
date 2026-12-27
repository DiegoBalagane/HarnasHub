using HarnasHub.Application.Common.Querying;
using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Calendar.CreateEvent;
using HarnasHub.Application.Features.Calendar.DeleteEvent;
using HarnasHub.Application.Features.Calendar.GetCalendarFeed;
using HarnasHub.Application.Features.Calendar.GetCalendarFeedToken;
using HarnasHub.Application.Features.Calendar.GetEventAvailability;
using HarnasHub.Application.Features.Calendar.GetUpcomingEvents;
using HarnasHub.Application.Features.Calendar.RevokeCalendarFeed;
using HarnasHub.Application.Features.Calendar.SetAvailability;
using HarnasHub.Application.Features.Calendar.UpdateEvent;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Api.Endpoints.Calendar;

/// <summary>Calendar events and availability endpoints under /api/calendar.</summary>
public class CalendarEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/calendar").WithTags("Calendar").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/feed-token", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetCalendarFeedTokenQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/feed-token", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new RevokeCalendarFeedCommand(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		// Outside the group: calendar apps cannot sign in, so the token in the address is the credential.
		// The global per-client rate limit applies.
		app.MapGet("/api/calendar/feed.ics", async (Guid user, string token, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetCalendarFeedQuery(user, token), cancellationToken);
			return result.Match(
				feed => Results.Text(feed, "text/calendar; charset=utf-8"),
				errors => errors.ToProblemResult());
		}).WithTags("Calendar").AllowAnonymous();

		group.MapGet("/events", async (bool? includePast, int? limit, int? offset, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetUpcomingEventsQuery(includePast ?? false, limit, offset), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).WithListLimit(ListLimits.Events);

		group.MapPost("/events", async (CreateEventRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new CreateEventCommand(request.Title, request.Type, request.StartsAtUtc, request.EndsAtUtc, request.Location, request.Url, request.Notes, request.Opponent, request.RepeatOn, request.RepeatWeeks ?? 1);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapPut("/events/{eventId:guid}", async (
			Guid eventId,
			UpdateEventRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var command = new UpdateEventCommand(
				eventId,
				request.Title,
				request.Type,
				request.StartsAtUtc,
				request.EndsAtUtc,
				request.Location,
				request.Url,
				request.Notes,
				request.Opponent);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapDelete("/events/{eventId:guid}", async (
			Guid eventId,
			bool? includeFollowing,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteEventCommand(eventId, includeFollowing ?? false), cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapGet("/events/{eventId:guid}/availability", async (
			Guid eventId,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetEventAvailabilityQuery(eventId), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapPost("/events/{eventId:guid}/availability", async (
			Guid eventId,
			SetAvailabilityRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var command = new SetAvailabilityCommand(eventId, request.Status);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(success => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}

/// <summary>Request body for POST /api/calendar/events.</summary>
public record CreateEventRequest(string Title, EventType Type, DateTime StartsAtUtc, DateTime? EndsAtUtc, string? Location, string? Url, string? Notes, string? Opponent, List<DayOfWeek>? RepeatOn = null, int? RepeatWeeks = null);

/// <summary>Request body for PUT /api/calendar/events/{eventId}.</summary>
public record UpdateEventRequest(string Title, EventType Type, DateTime StartsAtUtc, DateTime? EndsAtUtc, string? Location, string? Url, string? Notes, string? Opponent);

/// <summary>Request body for POST /api/calendar/events/{eventId}/availability.</summary>
public record SetAvailabilityRequest(AvailabilityStatus Status);
