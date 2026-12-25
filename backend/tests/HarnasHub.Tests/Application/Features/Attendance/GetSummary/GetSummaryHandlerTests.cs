using HarnasHub.Application.Features.Attendance.GetSummary;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Attendance.GetSummary;

public class GetSummaryHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_include_a_roster_player_with_zero_incidents()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var playerId = Guid.NewGuid();
		dbContext.Users.Add(new User
		{
			Id = playerId,
			DiscordId = playerId.ToString(),
			DisplayName = "Zenek",
			AccessLevel = AccessLevel.Player,
			RosterSlot = RosterSlot.Main,
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var handler = new GetSummaryHandler(dbContext);
		var result = await handler.Handle(new GetSummaryQuery(), CancellationToken.None);

		var entry = result.Value.Single();
		Assert.Equal("Zenek", entry.PlayerName);
		Assert.Equal(0, entry.LateCount);
		Assert.Equal(0, entry.AbsentCount);
	}

	[Fact]
	public async Task Should_count_late_and_absent_separately_per_player()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var playerId = Guid.NewGuid();
		dbContext.Users.Add(new User
		{
			Id = playerId,
			DiscordId = playerId.ToString(),
			DisplayName = "Zenek",
			AccessLevel = AccessLevel.Player,
			RosterSlot = RosterSlot.Main,
			CreatedAtUtc = DateTime.UtcNow
		});
		dbContext.AttendanceIncidents.Add(new AttendanceIncident
		{
			Id = Guid.NewGuid(),
			UserId = playerId,
			Type = AttendanceIncidentType.Late,
			OccurredOn = new DateOnly(2026, 9, 1),
			RecordedByUserId = Guid.NewGuid(),
			CreatedAtUtc = DateTime.UtcNow
		});
		dbContext.AttendanceIncidents.Add(new AttendanceIncident
		{
			Id = Guid.NewGuid(),
			UserId = playerId,
			Type = AttendanceIncidentType.Late,
			OccurredOn = new DateOnly(2026, 9, 5),
			RecordedByUserId = Guid.NewGuid(),
			CreatedAtUtc = DateTime.UtcNow
		});
		dbContext.AttendanceIncidents.Add(new AttendanceIncident
		{
			Id = Guid.NewGuid(),
			UserId = playerId,
			Type = AttendanceIncidentType.Absent,
			OccurredOn = new DateOnly(2026, 9, 10),
			RecordedByUserId = Guid.NewGuid(),
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var handler = new GetSummaryHandler(dbContext);
		var result = await handler.Handle(new GetSummaryQuery(), CancellationToken.None);

		var entry = result.Value.Single();
		Assert.Equal(2, entry.LateCount);
		Assert.Equal(1, entry.AbsentCount);
	}

	[Fact]
	public async Task Should_exclude_guests_and_the_coach()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var guestId = Guid.NewGuid();
		dbContext.Users.Add(new User
		{
			Id = guestId,
			DiscordId = guestId.ToString(),
			DisplayName = "Nowy",
			AccessLevel = AccessLevel.Guest,
			CreatedAtUtc = DateTime.UtcNow
		});
		var coachId = Guid.NewGuid();
		dbContext.Users.Add(new User
		{
			Id = coachId,
			DiscordId = coachId.ToString(),
			DisplayName = "Trener",
			AccessLevel = AccessLevel.Player,
			IsCoach = true,
			RosterSlot = RosterSlot.Main,
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var handler = new GetSummaryHandler(dbContext);
		var result = await handler.Handle(new GetSummaryQuery(), CancellationToken.None);

		Assert.Empty(result.Value);
	}

	[Theory]
	[InlineData(RosterSlot.Bench)]
	[InlineData(RosterSlot.StandIn)]
	[InlineData(null)]
	public async Task Should_include_everyone_off_the_main_roster(RosterSlot? rosterSlot)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var id = Guid.NewGuid();
		dbContext.Users.Add(new User
		{
			Id = id,
			DiscordId = id.ToString(),
			DisplayName = "Rezerwowy",
			AccessLevel = AccessLevel.Player,
			RosterSlot = rosterSlot,
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await new GetSummaryHandler(dbContext).Handle(new GetSummaryQuery(), CancellationToken.None);

		Assert.Equal("Rezerwowy", Assert.Single(result.Value).PlayerName);
	}

	[Fact]
	public async Task Should_leave_out_players_hidden_from_the_calendar()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var hiddenId = Guid.NewGuid();
		dbContext.Users.Add(new User
		{
			Id = hiddenId,
			DiscordId = hiddenId.ToString(),
			DisplayName = "Ukryty",
			AccessLevel = AccessLevel.Player,
			RosterSlot = RosterSlot.Main,
			ShowInCalendar = false,
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await new GetSummaryHandler(dbContext).Handle(new GetSummaryQuery(), CancellationToken.None);

		Assert.Empty(result.Value);
	}

	#endregion
}
