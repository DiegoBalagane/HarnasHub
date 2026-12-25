using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using HarnasHub.Application.Features.Availability.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Availability.GetWeekAvailability;

/// <summary>Handles <see cref="GetWeekAvailabilityQuery"/> by combining daily declarations with vacations, which win.</summary>
public class GetWeekAvailabilityHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetWeekAvailabilityQuery, ErrorOr<WeekAvailabilityDto>>
{
	#region Private Fields

	private const int DaysInWeek = 7;

	#endregion

	#region Public Methods

	public async Task<ErrorOr<WeekAvailabilityDto>> Handle(
		GetWeekAvailabilityQuery request,
		CancellationToken cancellationToken)
	{
		var weekStart = request.WeekStart;
		var weekEnd = weekStart.AddDays(DaysInWeek - 1);

		// Guests and the coach never appear; everyone outside the main five is bench, listed below it.
		var currentUserId = currentUser.UserId;
		var members = await dbContext.Users
			.WherePlaysInSquad()
			// Players hidden from the calendar are left out for everyone else but still get their own row, so they can edit their availability.
			.Where(user => user.ShowInCalendar || user.Id == currentUserId)
			.OrderBy(user => user.RosterSlot == RosterSlot.Main ? 0 : 1)
			.ThenBy(user => user.DisplayName)
			.Select(user => new { user.Id, user.DisplayName, user.InGameNickname, user.TeamRole, user.RosterSlot, user.ShowInCalendar })
			.ToListAsync(cancellationToken);

		var declaredDays = await dbContext.PlayerAvailabilityDays.AsNoTracking()
			.Where(day => day.Date >= weekStart && day.Date <= weekEnd)
			.ToListAsync(cancellationToken);

		var vacations = await dbContext.Vacations.AsNoTracking()
			.Where(vacation => vacation.StartDate <= weekEnd && vacation.EndDate >= weekStart)
			.ToListAsync(cancellationToken);

		var declaredByUserAndDate = declaredDays.ToDictionary(day => (day.UserId, day.Date));
		var vacationsByUser = vacations.ToLookup(vacation => vacation.UserId);

		var rows = members
			.Select(member => new MemberWeekDto(
				member.Id,
				member.DisplayName,
				member.InGameNickname,
				member.TeamRole?.ToString(),
				(member.RosterSlot == RosterSlot.Main ? RosterSlot.Main : RosterSlot.Bench).ToString(),
				BuildDays(weekStart, member.Id, declaredByUserAndDate, vacationsByUser),
				!member.ShowInCalendar))
			.ToList();

		return new WeekAvailabilityDto(rows);
	}

	#endregion

	#region Private Methods

	private static List<DayEntryDto> BuildDays(
		DateOnly weekStart,
		Guid userId,
		Dictionary<(Guid UserId, DateOnly Date), PlayerAvailabilityDay> declaredByUserAndDate,
		ILookup<Guid, Vacation> vacationsByUser)
	{
		var days = new List<DayEntryDto>(DaysInWeek);

		for (var offset = 0; offset < DaysInWeek; offset++)
		{
			var date = weekStart.AddDays(offset);
			var effective = EffectiveAvailabilityCalculator.Resolve(
				userId,
				date,
				declaredByUserAndDate,
				vacationsByUser);

			days.Add(new DayEntryDto(
				date,
				effective.Status,
				effective.From,
				effective.To,
				effective.IsVacation,
				effective.Note));
		}

		return days;
	}

	#endregion
}
