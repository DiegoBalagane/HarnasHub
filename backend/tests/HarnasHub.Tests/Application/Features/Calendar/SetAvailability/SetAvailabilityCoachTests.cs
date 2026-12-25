using HarnasHub.Application.Features.Calendar.SetAvailability;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Calendar.SetAvailability;

public class SetAvailabilityCoachTests
{
	#region Public Methods

	[Fact]
	public async Task Should_reject_the_coach()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = new SetAvailabilityHandler(
			dbContext,
			new TestCurrentUserService(Guid.NewGuid(), isCoach: true),
			new TestRealtimeNotifier());

		var command = new SetAvailabilityCommand(Guid.NewGuid(), AvailabilityStatus.Available);
		var result = await handler.Handle(command, CancellationToken.None);

		Assert.Equal("Availability.CoachHasNoAvailability", result.FirstError.Code);
		Assert.Empty(dbContext.Availabilities);
	}

	#endregion
}
