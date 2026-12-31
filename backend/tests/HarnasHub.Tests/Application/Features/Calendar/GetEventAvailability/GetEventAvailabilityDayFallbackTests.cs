using HarnasHub.Application.Features.Calendar.GetEventAvailability;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Calendar.GetEventAvailability;

public class GetEventAvailabilityDayFallbackTests
{
	#region Private Fields

	private readonly Guid _eventId = Guid.NewGuid();
	private readonly Guid _userId = Guid.NewGuid();

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(DayAvailabilityStatus.Available, "Available")]
	[InlineData(DayAvailabilityStatus.PartiallyAvailable, "Maybe")]
	[InlineData(DayAvailabilityStatus.Off, "Unavailable")]
	public async Task Should_use_the_day_status_when_the_event_is_unanswered(DayAvailabilityStatus day, string expected)
	{
		await using var db = await SeedAsync(day, answer: null);

		var member = await ReadAsync(db);

		Assert.Equal(expected, member.Status);
		Assert.True(member.FromDay);
	}

	// The seeded event starts at 00:30 Polish time.
	[Theory]
	[InlineData(0, 2, "Available")]
	[InlineData(18, 22, "Maybe")]
	public async Task Should_count_hours_of_the_day_when_the_event_starts_inside_them(int from, int to, string expected)
	{
		await using var db = await SeedAsync(DayAvailabilityStatus.PartiallyAvailable, answer: null);
		var day = db.PlayerAvailabilityDays.Single();
		day.AvailableFromLocal = new TimeOnly(from, 0);
		day.AvailableToLocal = new TimeOnly(to, 0);
		await db.SaveChangesAsync(CancellationToken.None);

		var member = await ReadAsync(db);

		Assert.Equal(expected, member.Status);
	}

	[Fact]
	public async Task Should_prefer_the_answer_to_the_event()
	{
		await using var db = await SeedAsync(DayAvailabilityStatus.Off, AvailabilityStatus.Available);

		var member = await ReadAsync(db);

		Assert.Equal("Available", member.Status);
		Assert.False(member.FromDay);
	}

	[Fact]
	public async Task Should_stay_unset_without_either()
	{
		await using var db = await SeedAsync(day: null, answer: null);

		var member = await ReadAsync(db);

		Assert.Equal("NotSet", member.Status);
		Assert.False(member.FromDay);
	}

	#endregion

	#region Private Methods

	private async Task<HarnasHub.Application.Features.Calendar.Shared.MemberAvailabilityDto> ReadAsync(TestApplicationDbContext db) =>
		(await new GetEventAvailabilityHandler(db).Handle(new GetEventAvailabilityQuery(_eventId), CancellationToken.None))
		.Value.Single();

	private async Task<TestApplicationDbContext> SeedAsync(DayAvailabilityStatus? day, AvailabilityStatus? answer)
	{
		var db = TestApplicationDbContext.Create();
		db.Users.Add(new User { Id = _userId, DiscordId = "1", DisplayName = "Player", AccessLevel = AccessLevel.Player });
		// A guest is not part of the squad, so the answer list has only the player.
		db.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "2", DisplayName = "Guest", AccessLevel = AccessLevel.Guest });
		// 23:30 UTC in winter is already the next day in Poland.
		db.Events.Add(new Event { Id = _eventId, Title = "T", StartsAtUtc = new DateTime(2026, 12, 25, 23, 30, 0, DateTimeKind.Utc) });

		if (day is not null)
		{
			db.PlayerAvailabilityDays.Add(new PlayerAvailabilityDay
			{
				Id = Guid.NewGuid(),
				UserId = _userId,
				Date = new DateOnly(2026, 12, 26),
				Status = day.Value
			});
		}

		if (answer is not null)
		{
			db.Availabilities.Add(new HarnasHub.Core.Entities.Availability
			{
				Id = Guid.NewGuid(),
				EventId = _eventId,
				UserId = _userId,
				Status = answer.Value
			});
		}

		await db.SaveChangesAsync(CancellationToken.None);
		return db;
	}

	#endregion
}
