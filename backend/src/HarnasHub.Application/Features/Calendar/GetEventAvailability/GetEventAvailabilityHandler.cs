using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using HarnasHub.Application.Common.Time;
using HarnasHub.Application.Features.Availability.Shared;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Calendar.GetEventAvailability;

/// <summary>Handles <see cref="GetEventAvailabilityQuery"/>: an answer to the event wins; without one, the member's status
/// for that day is reported (nothing is stored). Hours of a day count as available when the event starts inside them.</summary>
public class GetEventAvailabilityHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetEventAvailabilityQuery, ErrorOr<List<MemberAvailabilityDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<MemberAvailabilityDto>>> Handle(
		GetEventAvailabilityQuery request,
		CancellationToken cancellationToken)
	{
		var startsAtUtc = await dbContext.Events
			.Where(e => e.Id == request.EventId)
			.Select(e => (DateTime?)e.StartsAtUtc)
			.FirstOrDefaultAsync(cancellationToken);

		if (startsAtUtc is null)
		{
			return CalendarErrors.EventNotFound;
		}

		// Guests, the coach and players hidden from the calendar are left out here too, like in the weekly grid.
		var users = await dbContext.Users.AsNoTracking()
			.WherePlaysInSquad()
			.Where(u => u.ShowInCalendar)
			.OrderBy(u => u.DisplayName)
			.Select(u => new { u.Id, u.DisplayName, u.InGameNickname })
			.ToListAsync(cancellationToken);

		var answers = await dbContext.Availabilities.AsNoTracking()
			.Where(a => a.EventId == request.EventId)
			.ToDictionaryAsync(a => a.UserId, a => a.Status, cancellationToken);

		// Day declarations are made in the team's local calendar, so the event is matched by its Polish date.
		var startsAtLocal = TeamTime.ToLocal(startsAtUtc.Value);
		var date = DateOnly.FromDateTime(startsAtLocal);
		var startTime = TimeOnly.FromDateTime(startsAtLocal);
		var days = await dbContext.PlayerAvailabilityDays.AsNoTracking()
			.Where(d => d.Date == date)
			.ToDictionaryAsync(d => (d.UserId, d.Date), cancellationToken);
		var vacations = (await dbContext.Vacations.AsNoTracking()
				.Where(v => v.StartDate <= date && v.EndDate >= date)
				.ToListAsync(cancellationToken))
			.ToLookup(v => v.UserId);

		return users
			.Select(user =>
			{
				if (answers.TryGetValue(user.Id, out var answer))
				{
					return new MemberAvailabilityDto(user.Id, user.DisplayName, user.InGameNickname, answer.ToString());
				}

				var day = EffectiveAvailabilityCalculator.Resolve(user.Id, date, days, vacations);
				var status = ToEventStatus(day, startTime);

				return new MemberAvailabilityDto(
					user.Id, user.DisplayName, user.InGameNickname,
					status?.ToString() ?? EffectiveAvailabilityCalculator.NotSetStatus, status is not null);
			})
			.ToList();
	}

	#endregion

	#region Private Methods

	private static AvailabilityStatus? ToEventStatus(EffectiveAvailability day, TimeOnly startTime) => day.Status switch
	{
		nameof(DayAvailabilityStatus.Available) => AvailabilityStatus.Available,
		nameof(DayAvailabilityStatus.PartiallyAvailable) when day.From <= startTime && startTime < day.To => AvailabilityStatus.Available,
		nameof(DayAvailabilityStatus.PartiallyAvailable) => AvailabilityStatus.Maybe,
		nameof(DayAvailabilityStatus.Off) => AvailabilityStatus.Unavailable,
		_ => null
	};

	#endregion
}
