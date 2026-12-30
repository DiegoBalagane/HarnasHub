using HarnasHub.Application.Features.Tactics.GetTacticDetail;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Tactics.GetTacticDetail;

public class GetTacticDetailHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_return_steps_and_points_in_order_and_my_slots()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var me = Guid.NewGuid();
		dbContext.Users.Add(new User { Id = me, DiscordId = "1", DisplayName = "Me", TeamRole = TeamRole.AWPer });
		dbContext.UserSecondaryTeamRoles.Add(new UserSecondaryTeamRole { Id = Guid.NewGuid(), UserId = me, TeamRole = TeamRole.Support });
		var tactic = TacticSeed.Add(dbContext, MapName.Ancient, MapSide.CT, "Retake A");
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 1, Label = "A", AssignedUserId = me });
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 2, Label = "B", AssignedRole = TeamRole.AWPer });
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 3, Label = "C", AssignedRole = TeamRole.Support });
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 4, Label = "D", AssignedRole = TeamRole.Lurker });
		var later = TacticSeed.AddStep(tactic, 30, "Drugi moment");
		var first = TacticSeed.AddStep(tactic, 0, "Pierwszy moment");
		later.Order = 1;
		first.Order = 0;
		first.Points.Add(TacticSeed.Point(1, text: "Drugi"));
		first.Points.Add(TacticSeed.Point(0, text: "Pierwszy"));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var handler = new GetTacticDetailHandler(dbContext, new TestCurrentUserService(me));

		var result = await handler.Handle(new GetTacticDetailQuery(tactic.Id), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(["Pierwszy moment", "Drugi moment"], result.Value.Steps.Select(s => s.Title));
		Assert.Equal(["Pierwszy", "Drugi"], result.Value.Steps[0].Points.Select(p => p.Description));
		Assert.Equal([1, 2, 3], result.Value.MySlots);
	}

	[Fact]
	public async Task Should_return_not_found_for_an_unknown_tactic()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = new GetTacticDetailHandler(dbContext, new TestCurrentUserService(Guid.NewGuid()));

		var result = await handler.Handle(new GetTacticDetailQuery(Guid.NewGuid()), CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Equal("Tactics.NotFound", result.FirstError.Code);
	}

	#endregion
}
