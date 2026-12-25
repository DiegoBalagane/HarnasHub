using HarnasHub.Application.Features.Availability.SetVacation;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Availability.SetVacation;

public class SetVacationHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_reject_the_coach()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = new SetVacationHandler(
			dbContext,
			new TestCurrentUserService(Guid.NewGuid(), isCoach: true),
			new TestRealtimeNotifier());
		var today = DateOnly.FromDateTime(DateTime.UtcNow);

		var result = await handler.Handle(new SetVacationCommand(today, today, null), CancellationToken.None);

		Assert.Equal("Availability.CoachHasNoAvailability", result.FirstError.Code);
		Assert.Empty(dbContext.Vacations);
	}

	#endregion
}
