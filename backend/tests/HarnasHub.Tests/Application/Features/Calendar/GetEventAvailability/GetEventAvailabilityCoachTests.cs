using HarnasHub.Application.Features.Calendar.GetEventAvailability;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Calendar.GetEventAvailability;

public class GetEventAvailabilityCoachTests
{
	#region Public Methods

	[Fact]
	public async Task Should_leave_the_coach_out_of_the_answers()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var eventId = Guid.NewGuid();
		dbContext.Events.Add(new Event
		{
			Id = eventId,
			Title = "Trening",
			Type = EventType.Training,
			StartsAtUtc = DateTime.UtcNow.AddDays(1),
			CreatedByUserId = Guid.NewGuid(),
			CreatedAtUtc = DateTime.UtcNow
		});
		dbContext.Users.AddRange(CreateUser("Zawodnik", isCoach: false), CreateUser("Trener", isCoach: true));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await new GetEventAvailabilityHandler(dbContext)
			.Handle(new GetEventAvailabilityQuery(eventId), CancellationToken.None);

		Assert.Equal(["Zawodnik"], result.Value.Select(member => member.DisplayName));
	}

	#endregion

	#region Private Methods

	private static User CreateUser(string name, bool isCoach) => new()
	{
		Id = Guid.NewGuid(),
		DiscordId = name,
		DisplayName = name,
		AccessLevel = AccessLevel.Player,
		IsCoach = isCoach,
		CreatedAtUtc = DateTime.UtcNow
	};

	#endregion
}
