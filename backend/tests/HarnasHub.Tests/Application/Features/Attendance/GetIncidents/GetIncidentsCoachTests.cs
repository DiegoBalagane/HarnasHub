using HarnasHub.Application.Features.Attendance.GetIncidents;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Attendance.GetIncidents;

public class GetIncidentsCoachTests
{
	#region Public Methods

	[Fact]
	public async Task Should_leave_out_the_coachs_entries()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var coach = new User
		{
			Id = Guid.NewGuid(),
			DiscordId = "coach",
			DisplayName = "Trener",
			AccessLevel = AccessLevel.Player,
			IsCoach = true,
			CreatedAtUtc = DateTime.UtcNow
		};
		dbContext.Users.Add(coach);
		dbContext.AttendanceIncidents.Add(new AttendanceIncident
		{
			Id = Guid.NewGuid(),
			UserId = coach.Id,
			Type = AttendanceIncidentType.Late,
			OccurredOn = new DateOnly(2026, 9, 20),
			RecordedByUserId = Guid.NewGuid(),
			CreatedAtUtc = DateTime.UtcNow
		});
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var result = await new GetIncidentsHandler(dbContext).Handle(new GetIncidentsQuery(null), CancellationToken.None);

		Assert.Empty(result.Value);
	}

	#endregion
}
