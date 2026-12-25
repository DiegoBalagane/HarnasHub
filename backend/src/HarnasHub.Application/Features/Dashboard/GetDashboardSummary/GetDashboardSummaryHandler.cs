using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Availability.Shared;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Application.Features.Dashboard.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Dashboard.GetDashboardSummary;

/// <summary>Identity of one team member while the daily status lists are being built.</summary>
internal readonly record struct DashboardMember(
	Guid Id,
	string DisplayName,
	string? InGameNickname,
	string? TeamRole,
	string? RosterSlot,
	bool IsCoach);

/// <summary>Handles <see cref="GetDashboardSummaryQuery"/>.</summary>
public class GetDashboardSummaryHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetDashboardSummaryQuery, ErrorOr<DashboardSummaryDto>>
{
	#region Public Methods

	public async Task<ErrorOr<DashboardSummaryDto>> Handle(
		GetDashboardSummaryQuery request,
		CancellationToken cancellationToken)
	{
		var now = DateTime.UtcNow;

		var nextEvent = await dbContext.Events
			.Where(e => e.StartsAtUtc >= now)
			.OrderBy(e => e.StartsAtUtc)
			.Select(EventMappings.Projection)
			.FirstOrDefaultAsync(cancellationToken);

		// Often not the same as nextEvent (a training usually comes first) — this one drives the "prepare for the match" banner.
		var nextMatch = await dbContext.Events
			.Where(e => e.StartsAtUtc >= now && e.Opponent != null)
			.OrderBy(e => e.StartsAtUtc)
			.Select(EventMappings.Projection)
			.FirstOrDefaultAsync(cancellationToken);

		var userId = currentUser.UserId;

		var openTaskCount = await dbContext.Tasks
			.CountAsync(
				t => t.AssignedToUserId == userId && (t.Status == TaskItemStatus.Todo || t.Status == TaskItemStatus.NeedsRework),
				cancellationToken);

		var today = DateOnly.FromDateTime(now);
		var tomorrow = today.AddDays(1);

		// Same membership rule as the availability calendar: no Guests, no StandIns, and nobody with
		// neither a roster slot nor the Coach tag — "Pozostali" never shows up here either.
		var members = (await dbContext.Users
				.Where(user => user.AccessLevel != AccessLevel.Guest && user.RosterSlot != RosterSlot.StandIn)
				.Where(user => user.RosterSlot != null || user.IsCoach)
				.Where(user => user.ShowInCalendar)
				.OrderBy(user => user.DisplayName)
				.Select(user => new { user.Id, user.DisplayName, user.InGameNickname, user.TeamRole, user.RosterSlot, user.IsCoach })
				.ToListAsync(cancellationToken))
			.Select(user => new DashboardMember(
				user.Id,
				user.DisplayName,
				user.InGameNickname,
				user.TeamRole?.ToString(),
				user.RosterSlot?.ToString(),
				user.IsCoach))
			.ToList();

		var declaredDays = await dbContext.PlayerAvailabilityDays.AsNoTracking()
			.Where(day => day.Date == today || day.Date == tomorrow)
			.ToListAsync(cancellationToken);

		var vacations = await dbContext.Vacations.AsNoTracking()
			.Where(vacation => vacation.StartDate <= tomorrow && vacation.EndDate >= today)
			.ToListAsync(cancellationToken);

		var declaredByUserAndDate = declaredDays.ToDictionary(day => (day.UserId, day.Date));
		var vacationsByUser = vacations.ToLookup(vacation => vacation.UserId);
		var events = await GetEventsAsync(today, tomorrow, cancellationToken);

		var recentRatings = await dbContext.PlayerMatchStats
			.Where(stat => stat.UserId == userId)
			.Join(dbContext.MatchResults, stat => stat.MatchResultId, match => match.Id, (stat, match) => new { stat.Rating, match.PlayedAtUtc })
			.OrderByDescending(x => x.PlayedAtUtc)
			.Take(5)
			.Select(x => x.Rating)
			.ToListAsync(cancellationToken);

		var myRecentPerformance = recentRatings.Count == 0
			? null
			: new MyRecentPerformanceDto(Math.Round(recentRatings.Average(), 2), recentRatings.Count);

		var lastMatch = await dbContext.MatchResults
			.OrderByDescending(match => match.PlayedAtUtc)
			.Select(match => new LastMatchResultDto(
				match.Id, match.Opponent, match.OurScore, match.OpponentScore, match.OurScore > match.OpponentScore, match.PlayedAtUtc, match.MapName))
			.FirstOrDefaultAsync(cancellationToken);

		var attendanceCutoff = today.AddDays(-30);
		var incidentCounts = await dbContext.AttendanceIncidents
			.Where(incident => incident.OccurredOn >= attendanceCutoff
				&& dbContext.Users.Any(user => user.Id == incident.UserId && user.ShowInCalendar))
			.GroupBy(incident => incident.Type)
			.Select(g => new { Type = g.Key, Count = g.Count() })
			.ToDictionaryAsync(x => x.Type, x => x.Count, cancellationToken);
		var attendance = new TeamAttendanceSummaryDto(
			incidentCounts.GetValueOrDefault(AttendanceIncidentType.Late),
			incidentCounts.GetValueOrDefault(AttendanceIncidentType.Absent));

		return new DashboardSummaryDto(
			nextEvent,
			openTaskCount,
			BuildDay(today, members, declaredByUserAndDate, vacationsByUser, events),
			BuildDay(tomorrow, members, declaredByUserAndDate, vacationsByUser, events),
			myRecentPerformance,
			lastMatch,
			attendance,
			nextMatch);
	}

	#endregion

	#region Private Methods

	/// <summary>Loads every event starting between the beginning of <paramref name="from"/> and the end of <paramref name="to"/>.</summary>
	private async Task<List<EventDto>> GetEventsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
	{
		var rangeStart = ToUtcDayStart(from);
		var rangeEnd = ToUtcDayStart(to.AddDays(1));

		return await dbContext.Events
			.Where(e => e.StartsAtUtc >= rangeStart && e.StartsAtUtc < rangeEnd)
			.OrderBy(e => e.StartsAtUtc)
			.Select(EventMappings.Projection)
			.ToListAsync(cancellationToken);
	}

	private static DailyTeamStatusDto BuildDay(
		DateOnly date,
		List<DashboardMember> members,
		IReadOnlyDictionary<(Guid UserId, DateOnly Date), PlayerAvailabilityDay> declaredByUserAndDate,
		ILookup<Guid, Vacation> vacationsByUser,
		List<EventDto> events)
	{
		var statuses = members
			.Select(member =>
			{
				var effective = EffectiveAvailabilityCalculator.Resolve(
					member.Id,
					date,
					declaredByUserAndDate,
					vacationsByUser);

				return new MemberDayStatusDto(
					member.Id,
					member.DisplayName,
					member.InGameNickname,
					member.TeamRole,
					member.RosterSlot,
					member.IsCoach,
					effective.Status,
					effective.From,
					effective.To,
					effective.IsVacation);
			})
			.ToList();

		var dayEvent = events.FirstOrDefault(e => DateOnly.FromDateTime(e.StartsAtUtc) == date);

		return new DailyTeamStatusDto(date, statuses, dayEvent);
	}

	private static DateTime ToUtcDayStart(DateOnly date) =>
		DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

	#endregion
}
