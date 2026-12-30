using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Application.Features.Tactics.UpdateTactic;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Tactics.UpdateTactic;

public class UpdateTacticHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_replace_the_steps_and_update_the_players_in_place()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var tactic = TacticSeed.Add(dbContext, name: "Old name");
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 1, Label = "Stary" });
		var oldStep = TacticSeed.AddStep(tactic);
		oldStep.Points.Add(TacticSeed.Point(0));
		oldStep.Throws.Add(TacticSeed.Throw(1, 10f));
		oldStep.Positions.Add(new TacticStepPosition { Slot = 1, X = 0.1f, Y = 0.1f });
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var notifier = new TestRealtimeNotifier();
		var handler = new UpdateTacticHandler(dbContext, new TestCurrentUserService(Guid.NewGuid(), "Coach"), notifier);

		var players = TacticContentFactory.DefaultPlayers();
		players[0] = players[0] with { Label = "Wejście" };
		var steps = new List<TacticStepDto>
		{
			new(TacticPhase.Setup, 0, "Ustawienie", null, null, null, [], [], [new(0.2f, 0.3f, "Smoke z Palace")]),
			new(TacticPhase.ExecuteA, 40, "Wejście na A", null, null, null, [], [], [])
		};
		var command = new UpdateTacticCommand(tactic.Id, "Eco rush B", EconomyType.Eco, "Nowa notatka", players, steps);

		var result = await handler.Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal("Eco rush B", result.Value.Name);
		Assert.Equal("Eco", result.Value.Economy);
		Assert.Equal(["Ustawienie", "Wejście na A"], result.Value.Steps.Select(s => s.Title));
		Assert.Equal("Wejście", result.Value.Players[0].Label);
		Assert.Equal(5, dbContext.TacticPlayers.Count());
		Assert.Equal(2, dbContext.TacticSteps.Count());
		Assert.Equal("Smoke z Palace", Assert.Single(dbContext.TacticPoints).Description);
		Assert.Empty(dbContext.TacticThrows);
		Assert.Empty(dbContext.TacticStepPositions);
		Assert.Equal(["tactics"], notifier.Topics);
	}

	[Fact]
	public async Task Should_refuse_to_newly_assign_a_coach_who_does_not_play()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var coach = AddCoach(dbContext);
		var tactic = TacticSeed.Add(dbContext, name: "Stara");
		TacticSeed.AddStep(tactic);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var notifier = new TestRealtimeNotifier();
		var handler = new UpdateTacticHandler(dbContext, new TestCurrentUserService(Guid.NewGuid(), "Manager"), notifier);

		var players = TacticContentFactory.DefaultPlayers();
		players[0] = players[0] with { AssignedUserId = coach.Id };
		var inSlot = await handler.Handle(
			new UpdateTacticCommand(tactic.Id, "Nowa", EconomyType.Eco, null, players, TacticContentFactory.DefaultSteps()),
			CancellationToken.None);
		var onNote = await handler.Handle(
			new UpdateTacticCommand(
				tactic.Id, "Nowa", EconomyType.Eco, null, TacticContentFactory.DefaultPlayers(),
				[new TacticStepDto(TacticPhase.Setup, 0, "Ustawienie", null, null, null, [], [], [new(0.2f, 0.3f, "x", null, coach.Id)])]),
			CancellationToken.None);

		Assert.Equal("Tactics.CoachDoesNotPlay", inSlot.FirstError.Code);
		Assert.Equal("Tactics.CoachDoesNotPlay", onNote.FirstError.Code);
		Assert.Equal("Stara", dbContext.Tactics.Single().Name);
		Assert.Empty(notifier.Topics);
	}

	[Fact]
	public async Task Should_keep_a_coach_assigned_earlier()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var coach = AddCoach(dbContext);
		var tactic = TacticSeed.Add(dbContext);
		tactic.Players.Add(new TacticPlayer { TacticId = tactic.Id, Slot = 1, AssignedUserId = coach.Id });
		TacticSeed.AddStep(tactic).Points.Add(TacticSeed.Point(0, user: coach.Id));
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var handler = new UpdateTacticHandler(
			dbContext, new TestCurrentUserService(Guid.NewGuid(), "Manager"), new TestRealtimeNotifier());

		var players = TacticContentFactory.DefaultPlayers();
		players[0] = players[0] with { AssignedUserId = coach.Id };
		var steps = new List<TacticStepDto>
		{
			new(TacticPhase.Setup, 0, "Ustawienie", null, null, null, [], [], [new(0.2f, 0.3f, "x", null, coach.Id)])
		};

		var result = await handler.Handle(
			new UpdateTacticCommand(tactic.Id, "Nowa", EconomyType.Eco, null, players, steps), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(coach.Id, result.Value.Players[0].AssignedUserId);
		Assert.Equal(coach.Id, result.Value.Steps[0].Points[0].AssignedUserId);
	}

	[Fact]
	public async Task Should_return_not_found_for_an_unknown_tactic()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var notifier = new TestRealtimeNotifier();
		var handler = new UpdateTacticHandler(dbContext, new TestCurrentUserService(Guid.NewGuid(), "Coach"), notifier);

		var command = new UpdateTacticCommand(Guid.NewGuid(), "Name", EconomyType.Eco, null, [], []);
		var result = await handler.Handle(command, CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Equal("Tactics.NotFound", result.FirstError.Code);
		Assert.Empty(notifier.Topics);
	}

	#endregion

	#region Private Methods

	private static User AddCoach(TestApplicationDbContext dbContext)
	{
		var coach = new User { Id = Guid.NewGuid(), DisplayName = "Trener", AccessLevel = AccessLevel.Player, IsCoach = true };
		dbContext.Users.Add(coach);

		return coach;
	}

	#endregion
}
