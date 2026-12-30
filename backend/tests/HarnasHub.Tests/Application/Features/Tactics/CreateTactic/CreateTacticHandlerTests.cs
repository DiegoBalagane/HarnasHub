using HarnasHub.Application.Features.Tactics.CreateTactic;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Tactics.CreateTactic;

public class CreateTacticHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_create_a_tactic_with_five_players_and_one_empty_step_and_notify()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var userId = Guid.NewGuid();
		var currentUser = new TestCurrentUserService(userId, "Manager");
		var notifier = new TestRealtimeNotifier();
		var handler = new CreateTacticHandler(dbContext, currentUser, notifier);

		var command = new CreateTacticCommand(MapName.Mirage, MapSide.T, "Eco rush B", EconomyType.Eco, "Wszyscy na B.");
		var result = await handler.Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal("Eco rush B", result.Value.Name);
		Assert.Equal(userId, result.Value.CreatedByUserId);
		Assert.Equal(["Gracz 1", "Gracz 2", "Gracz 3", "Gracz 4", "Gracz 5"], result.Value.Players.Select(p => p.Label));
		var step = Assert.Single(result.Value.Steps);
		Assert.Equal((TacticPhase.Setup, 0, "Ustawienie"), (step.Phase, step.Second, step.Title));
		Assert.Empty(result.Value.MySlots);
		Assert.Equal(["tactics"], notifier.Topics);

		var stored = dbContext.Tactics.Single();
		Assert.Equal(MapName.Mirage, stored.MapName);
		Assert.Equal(MapSide.T, stored.Side);
	}

	[Fact]
	public async Task Should_store_the_given_content_and_add_its_throws_to_the_library()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var notifier = new TestRealtimeNotifier();
		var handler = new CreateTacticHandler(dbContext, new TestCurrentUserService(Guid.NewGuid(), "Coach"), notifier);
		var lineup = new TacticThrowLineupDto(1200, -300, -160, -28.4f, 171.2f, ThrowStyle.Jumping, true, 0.7f, 0.6f);
		var step = new TacticStepDto(
			TacticPhase.ExecuteA, 48, "Wejście na A", "Najpierw dymne.", 0.5f, 0.4f,
			[new TacticStepPositionDto(1, 0.8f, 0.6f, [0.77f, 0.66f], true, "Pilnuje")],
			[
				new TacticThrowDto(1, GrenadeType.Smoke, 0.8f, 0.6f, 0.4f, 0.7f, 48.4f, "Odcina CT.", null, lineup),
				new TacticThrowDto(null, GrenadeType.Flash, null, null, 0.2f, 0.2f)
			],
			[new TacticPointDto(0.1f, 0.1f, "Uważaj", null, null, TeamRole.AWPer)]);
		var players = Enumerable.Range(1, 5).Select(slot => new TacticPlayerDto(slot, slot == 1 ? "Wejście" : " ", "Zadanie")).ToList();

		var result = await handler.Handle(
			new CreateTacticCommand(MapName.Mirage, MapSide.T, "A", EconomyType.FullBuy, null, players, [step], true),
			CancellationToken.None);

		Assert.Equal(["Wejście", "Gracz 2"], result.Value.Players.Take(2).Select(p => p.Label));
		var stored = Assert.Single(result.Value.Steps);
		Assert.Equal((0.5f, 0.4f), (stored.BombX, stored.BombY));
		Assert.Equal([0.77f, 0.66f], stored.Positions.Single().Path);
		Assert.True(stored.Positions.Single().IsRotation);
		Assert.Equal(lineup, stored.Throws[0].Lineup);
		Assert.Equal("Uważaj", stored.Points.Single().Description);
		var entry = Assert.Single(dbContext.NadeEntries);
		Assert.Equal("Odcina CT.", entry.Description);
		Assert.Equal(entry.Id, stored.Throws[0].NadeEntryId);
		// Without a start there is nothing to add to the library.
		Assert.Null(stored.Throws[1].NadeEntryId);
		Assert.Equal(["tactics", "nades"], notifier.Topics);
	}

	[Theory]
	[InlineData(RosterSlot.Bench, true)]
	[InlineData(null, true)]
	[InlineData(RosterSlot.Main, false)]
	public async Task Should_accept_a_coach_only_when_in_the_main_five(RosterSlot? slot, bool refused)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var coach = new User
		{
			Id = Guid.NewGuid(),
			DisplayName = "Trener",
			AccessLevel = AccessLevel.Player,
			IsCoach = true,
			RosterSlot = slot
		};
		dbContext.Users.Add(coach);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var handler = new CreateTacticHandler(
			dbContext, new TestCurrentUserService(Guid.NewGuid(), "Manager"), new TestRealtimeNotifier());
		var players = TacticContentFactory.DefaultPlayers();
		players[0] = players[0] with { AssignedUserId = coach.Id };

		var result = await handler.Handle(
			new CreateTacticCommand(MapName.Mirage, MapSide.T, "A", EconomyType.Eco, null, players),
			CancellationToken.None);

		Assert.Equal(refused, result.IsError);
	}

	#endregion
}
