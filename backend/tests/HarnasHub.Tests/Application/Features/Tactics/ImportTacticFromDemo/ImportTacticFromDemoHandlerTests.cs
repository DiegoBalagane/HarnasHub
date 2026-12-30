#region Usings

using HarnasHub.Application.Features.Tactics.ImportTacticFromDemo;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.Tactics.ImportTacticFromDemo;

/// <summary>Covers saving demo grenades as a tactic, with and without adding them to the nade library.</summary>
public class ImportTacticFromDemoHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_split_the_throws_into_steps_and_give_the_throwers_slots()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var notifier = new TestRealtimeNotifier();
		var handler = CreateHandler(dbContext, notifier);

		var command = Command(addToLibrary: false,
			Nade(GrenadeType.Flash, 30f, landX: 0.7f, thrower: "ola"),
			Nade(GrenadeType.Smoke, 14.2f, landX: 0.3f),
			Nade(GrenadeType.Molotov, 20f));
		var result = await handler.Handle(command, CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(["Granaty od 0:14", "Granaty od 0:30"], result.Value.Steps.Select(s => s.Title));
		Assert.Equal([14, 30], result.Value.Steps.Select(s => s.Second!.Value));
		Assert.Equal(["kacper", "ola", "Gracz 3"], result.Value.Players.Take(3).Select(p => p.Label));
		var first = result.Value.Steps[0];
		Assert.Equal([0.3f, 0.5f], first.Throws.Select(t => t.LandX));
		Assert.All(first.Throws, t => Assert.Equal(1, t.Slot));
		var position = Assert.Single(first.Positions);
		Assert.Equal((1, 0.1f, 0.2f), (position.Slot, position.X, position.Y));
		Assert.All(result.Value.Steps.SelectMany(s => s.Throws), t => Assert.Null(t.NadeEntryId));
		Assert.Empty(dbContext.NadeEntries);
		Assert.Equal(["tactics"], notifier.Topics);
	}

	[Fact]
	public async Task Should_leave_the_sixth_thrower_without_a_slot_and_start_a_new_step_when_one_is_full()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = CreateHandler(dbContext, new TestRealtimeNotifier());
		var grenades = Enumerable.Range(0, 11).Select(i => Nade(GrenadeType.Smoke, 5f + i * 0.1f, thrower: $"p{i % 6}")).ToArray();

		var result = await handler.Handle(Command(addToLibrary: false, grenades), CancellationToken.None);

		Assert.Equal([10, 1], result.Value.Steps.Select(s => s.Throws.Count));
		Assert.Null(result.Value.Steps[0].Throws[5].Slot);
	}

	[Fact]
	public async Task Should_add_new_library_entries_with_throw_pins_and_a_generated_title()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var notifier = new TestRealtimeNotifier();
		var handler = CreateHandler(dbContext, notifier);

		var result = await handler.Handle(Command(addToLibrary: true, Nade(GrenadeType.Smoke, 10f)), CancellationToken.None);

		var entry = Assert.Single(dbContext.NadeEntries);
		Assert.StartsWith("Dymna", entry.Title);
		Assert.Equal(0.1f, entry.ThrowX);
		Assert.Equal(0.5f, entry.LandingX);
		Assert.Equal(entry.Id, result.Value.Steps.Single().Throws.Single().NadeEntryId);
		Assert.Equal(["tactics", "nades"], notifier.Topics);
	}

	[Fact]
	public async Task Should_link_an_existing_nearby_entry_and_dedupe_within_the_import()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var existing = new NadeEntry
		{
			Id = Guid.NewGuid(),
			MapName = MapName.Mirage,
			Type = GrenadeType.Smoke,
			Title = "Window",
			LandingX = 0.51f,
			LandingY = 0.5f
		};
		dbContext.NadeEntries.Add(existing);
		await dbContext.SaveChangesAsync();
		var handler = CreateHandler(dbContext, new TestRealtimeNotifier());

		var command = Command(addToLibrary: true,
			Nade(GrenadeType.Smoke, 5f),
			Nade(GrenadeType.Molotov, 8f, landX: 0.2f),
			Nade(GrenadeType.Molotov, 9f, landX: 0.205f));
		var result = await handler.Handle(command, CancellationToken.None);

		var throws = result.Value.Steps.Single().Throws;
		Assert.Equal(existing.Id, throws[0].NadeEntryId);
		Assert.Equal(throws[1].NadeEntryId, throws[2].NadeEntryId);
		Assert.Equal(2, dbContext.NadeEntries.Count());
	}

	[Fact]
	public async Task Should_record_the_side_and_not_merge_a_lineup_of_the_other_side()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var ctSmoke = new NadeEntry
		{
			Id = Guid.NewGuid(),
			MapName = MapName.Mirage,
			Type = GrenadeType.Smoke,
			Side = MapSide.CT,
			Title = "CT smoke",
			LandingX = 0.5f,
			LandingY = 0.5f
		};
		dbContext.NadeEntries.Add(ctSmoke);
		await dbContext.SaveChangesAsync();
		var handler = CreateHandler(dbContext, new TestRealtimeNotifier());

		var result = await handler.Handle(Command(addToLibrary: true, Nade(GrenadeType.Smoke, 5f)), CancellationToken.None);

		var linkedId = result.Value.Steps.Single().Throws.Single().NadeEntryId;
		Assert.NotEqual(ctSmoke.Id, linkedId);
		Assert.Equal(MapSide.T, dbContext.NadeEntries.Single(n => n.Id == linkedId).Side);
	}

	[Fact]
	public async Task Should_put_positions_in_the_first_step_and_use_the_given_texts()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = CreateHandler(dbContext, new TestRealtimeNotifier());
		var command = Command(addToLibrary: true, Nade(GrenadeType.Smoke, 10f) with { Title = "Jungle", Description = new string('x', 250) })
			with
		{ Positions = [new ImportedPositionInput(0.4f, 0.6f, "Palace")] };

		var result = await handler.Handle(command, CancellationToken.None);

		var step = result.Value.Steps.Single();
		Assert.Equal("Palace", step.Points.Single().Description);
		Assert.Equal(200, step.Throws.Single().Purpose!.Length);
		var entry = Assert.Single(dbContext.NadeEntries);
		Assert.Equal(("Jungle", 250), (entry.Title, entry.Description!.Length));
	}

	[Theory]
	[InlineData(5, 0.5f, true)]
	[InlineData(6, 0.5f, false)]
	[InlineData(1, 1.1f, false)]
	public void Should_limit_the_positions(int count, float x, bool valid)
	{
		var command = Command(addToLibrary: false, Nade(GrenadeType.Smoke, 1f))
			with
		{ Positions = [.. Enumerable.Range(0, count).Select(_ => new ImportedPositionInput(x, 0.5f, null))] };

		Assert.Equal(valid, new ImportTacticFromDemoCommandValidator().Validate(command).IsValid);
	}

	#endregion

	#region Private Methods

	private static ImportTacticFromDemoHandler CreateHandler(TestApplicationDbContext dbContext, TestRealtimeNotifier notifier) =>
		new(dbContext, new TestCurrentUserService(Guid.NewGuid(), "Coach"), notifier);

	private static ImportTacticFromDemoCommand Command(bool addToLibrary, params ImportedNadeInput[] grenades) =>
		new(MapName.Mirage, MapSide.T, "Mid exec", EconomyType.FullBuy, null, grenades, addToLibrary);

	private static ImportedNadeInput Nade(GrenadeType type, float seconds, float landX = 0.5f, string thrower = "kacper") =>
		new(type, thrower, 0.1f, 0.2f, landX, 0.5f, seconds);

	#endregion
}
