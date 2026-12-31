#region Usings

using HarnasHub.Application.Features.Tactics.GetMyTacticTasks;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Tactics;

public class MyTacticTasksTests
{
	#region Public Methods

	[Fact]
	public async Task Lists_my_slot_its_throws_and_rotations_and_the_points_for_me_and_my_roles()
	{
		await using var db = TestApplicationDbContext.Create();
		var me = Guid.NewGuid();
		db.Users.Add(new User { Id = me, DiscordId = "1", DisplayName = "Me", TeamRole = TeamRole.AWPer });
		db.UserSecondaryTeamRoles.Add(new UserSecondaryTeamRole { Id = Guid.NewGuid(), UserId = me, TeamRole = TeamRole.Support });
		var tactic = TacticSeed.Add(db);
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 1, Label = "AWP", Task = "Mid.", AssignedRole = TeamRole.AWPer });
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 2, Label = "Lurk", AssignedRole = TeamRole.Lurker });
		var first = TacticSeed.AddStep(tactic, 0, "Ustawienie");
		first.Positions.Add(new TacticStepPosition { Slot = 1, X = 0.1f, Y = 0.1f });
		first.Points.Add(TacticSeed.Point(0, text: "lurk", role: TeamRole.Lurker));
		first.Points.Add(TacticSeed.Point(1, text: "support", role: TeamRole.Support));
		var second = TacticSeed.AddStep(tactic, 40, "Wejście");
		second.Positions.Add(new TacticStepPosition { Slot = 1, X = 0.1f, Y = 0.1f, IsRotation = true });
		second.Throws.Add(TacticSeed.Throw(1, 41.6f));
		second.Throws.Add(TacticSeed.Throw(2, 42f));
		second.Points.Add(TacticSeed.Point(0, text: "mine", user: me));
		await db.SaveChangesAsync();
		var handler = new GetMyTacticTasksHandler(db, new TestCurrentUserService(me));

		var result = await handler.Handle(new GetMyTacticTasksQuery(null), CancellationToken.None);
		var otherMap = await handler.Handle(new GetMyTacticTasksQuery(MapName.Nuke), CancellationToken.None);

		Assert.Equal(
			[
				(MyTacticTaskKind.Player, (int?)null, (int?)null, "Mid."),
				(MyTacticTaskKind.Point, 1, 0, "support"),
				(MyTacticTaskKind.Throw, 2, 41, null),
				(MyTacticTaskKind.Position, 2, 40, null),
				(MyTacticTaskKind.Point, 2, 40, "mine")
			],
			result.Value.Select(t => (t.Kind, t.StepNumber, t.Second, t.Description)));
		Assert.All(result.Value, t => Assert.Equal(tactic.Economy.ToString(), t.Economy));
		Assert.Empty(otherMap.Value);
	}

	[Fact]
	public async Task Names_the_library_grenade_of_a_task_by_its_id()
	{
		await using var db = TestApplicationDbContext.Create();
		var me = Guid.NewGuid();
		db.Users.Add(new User { Id = me, DiscordId = "1", DisplayName = "Me" });
		var nade = new NadeEntry { Id = Guid.NewGuid(), MapName = MapName.Mirage, Title = "Smoke CT" };
		db.NadeEntries.Add(nade);
		var tactic = TacticSeed.Add(db);
		TacticSeed.AddStep(tactic).Points.Add(TacticSeed.Point(0, text: "mine", user: me, nade: nade.Id));
		await db.SaveChangesAsync();
		var handler = new GetMyTacticTasksHandler(db, new TestCurrentUserService(me));

		var result = await handler.Handle(new GetMyTacticTasksQuery(null), CancellationToken.None);

		var task = Assert.Single(result.Value);
		Assert.Equal((nade.Id, "Smoke CT"), (task.NadeEntryId, task.NadeTitle));
	}

	#endregion
}
