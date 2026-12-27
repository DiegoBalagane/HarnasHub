#region Usings

using HarnasHub.Application.Features.Tactics.GetMyTacticPoints;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Application.Features.Tactics.UpdateTactic;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Tactics;

public class MyTacticPointsTests
{
	#region Public Methods

	[Fact]
	public async Task Lists_points_for_me_and_for_my_roles_with_their_numbers()
	{
		await using var db = TestApplicationDbContext.Create();
		var me = Guid.NewGuid();
		var tacticId = Guid.NewGuid();
		db.Users.Add(new User { Id = me, DiscordId = "1", DisplayName = "Me", TeamRole = TeamRole.AWPer });
		db.UserSecondaryTeamRoles.Add(new UserSecondaryTeamRole { Id = Guid.NewGuid(), UserId = me, TeamRole = TeamRole.Support });
		db.Tactics.Add(new Tactic { Id = tacticId, Name = "B", MapName = MapName.Mirage });
		db.TacticPoints.Add(Point(tacticId, 1, "lurk", role: TeamRole.Lurker));
		db.TacticPoints.Add(Point(tacticId, 2, "awp", role: TeamRole.AWPer));
		db.TacticPoints.Add(Point(tacticId, 3, "mine", user: me));
		db.TacticPoints.Add(Point(tacticId, 4, "support", role: TeamRole.Support));
		await db.SaveChangesAsync();

		var result = await new GetMyTacticPointsHandler(db, new TestCurrentUserService(me))
			.Handle(new GetMyTacticPointsQuery(null), CancellationToken.None);
		var otherMap = await new GetMyTacticPointsHandler(db, new TestCurrentUserService(me))
			.Handle(new GetMyTacticPointsQuery(MapName.Nuke), CancellationToken.None);

		Assert.Equal([2, 3, 4], result.Value.Select(p => p.Number));
		Assert.Empty(otherMap.Value);
	}

	[Fact]
	public void A_point_is_for_a_player_or_a_role_but_not_both()
	{
		var point = new TacticPointInput(0.5f, 0.5f, "x", null, Guid.NewGuid(), TeamRole.AWPer);
		var command = new UpdateTacticCommand(Guid.NewGuid(), "B", default, null, [point]);

		var errors = new UpdateTacticCommandValidator().Validate(command).Errors;

		Assert.Contains(errors, e => e.ErrorMessage.Contains("nie obu naraz"));
	}

	#endregion

	#region Private Methods

	private static TacticPoint Point(Guid tacticId, int order, string text, Guid? user = null, TeamRole? role = null) => new()
	{
		Id = Guid.NewGuid(),
		TacticId = tacticId,
		Order = order,
		Description = text,
		AssignedUserId = user,
		AssignedRole = role
	};

	#endregion
}
