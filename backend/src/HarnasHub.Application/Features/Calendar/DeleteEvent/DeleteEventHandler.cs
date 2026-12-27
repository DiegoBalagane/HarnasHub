using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Calendar.DeleteEvent;

/// <summary>Handles <see cref="DeleteEventCommand"/>, removing the event and its dependents through <see cref="EventRemoval"/>.</summary>
public class DeleteEventHandler(IApplicationDbContext dbContext, IRealtimeNotifier realtimeNotifier, IDiscordNotifier discordNotifier)
	: IRequestHandler<DeleteEventCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(DeleteEventCommand request, CancellationToken cancellationToken)
	{
		var calendarEvent = await dbContext.Events
			.FirstOrDefaultAsync(e => e.Id == request.EventId, cancellationToken);

		if (calendarEvent is null)
		{
			return CalendarErrors.EventNotFound;
		}

		// Earlier events of the series stay: they are the attendance history.
		var removed = request.IncludeFollowing && calendarEvent.SeriesId is { } seriesId
			? await dbContext.Events
				.Where(e => e.SeriesId == seriesId && e.StartsAtUtc >= calendarEvent.StartsAtUtc)
				.OrderBy(e => e.StartsAtUtc)
				.ToListAsync(cancellationToken)
			: [calendarEvent];

		await EventRemoval.StageAsync(dbContext, removed, cancellationToken);
		await dbContext.SaveChangesAsync(cancellationToken);

		if (calendarEvent.Type == EventType.Match)
		{
			await discordNotifier.SendAsync(DiscordChannel.MatchSchedule, MatchEventFormatter.Deleted(calendarEvent, removed.Count), cancellationToken);
		}

		await realtimeNotifier.NotifyAsync("calendar", cancellationToken);
		await realtimeNotifier.NotifyAsync("dashboard", cancellationToken);

		return Result.Success;
	}

	#endregion
}
