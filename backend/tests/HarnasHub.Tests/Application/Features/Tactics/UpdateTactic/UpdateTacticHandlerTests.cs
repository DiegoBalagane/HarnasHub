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
}
