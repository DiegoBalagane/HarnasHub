#region Usings

using HarnasHub.Application.Features.Nades.UpdateNade;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.UpdateNade;

/// <summary>Covers who may edit a nade entry and which fields change.</summary>
public class UpdateNadeHandlerTests
{
	#region Private Fields

	private readonly Guid _authorId = Guid.NewGuid();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_replace_the_editable_fields_and_keep_map_and_pin_when_the_author_edits()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var nadeId = await SeedNadeAsync(dbContext);
		var notifier = new TestRealtimeNotifier();
		var handler = new UpdateNadeHandler(dbContext, new TestCurrentUserService(_authorId), notifier);

		var result = await handler.Handle(Command(nadeId), CancellationToken.None);

		Assert.False(result.IsError);
		var stored = await dbContext.NadeEntries.SingleAsync();
		Assert.Equal(GrenadeType.Flash, stored.Type);
		Assert.Equal("Window flash", stored.Title);
		Assert.Equal(MapSide.CT, stored.Side);
		Assert.Equal("Run and throw", stored.Description);
		Assert.Null(stored.YoutubeUrl);
		Assert.Equal(MapName.Mirage, stored.MapName);
		Assert.Equal(0.4f, stored.LandingX);
		Assert.Equal(MapSide.CT, result.Value.Side);
		Assert.Equal(["nades"], notifier.Topics);
	}

	[Theory]
	[InlineData("Manager", false)]
	[InlineData("Player", true)]
	public async Task Should_allow_the_manager_and_the_coach_to_edit_someone_elses_entry(string role, bool isCoach)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var nadeId = await SeedNadeAsync(dbContext);
		var user = new TestCurrentUserService(Guid.NewGuid(), role, isCoach);
		var handler = new UpdateNadeHandler(dbContext, user, new TestRealtimeNotifier());

		var result = await handler.Handle(Command(nadeId), CancellationToken.None);

		Assert.False(result.IsError);
	}

	[Fact]
	public async Task Should_reject_a_teammate_who_is_neither_the_author_nor_coach_or_manager()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var nadeId = await SeedNadeAsync(dbContext);
		var notifier = new TestRealtimeNotifier();
		var handler = new UpdateNadeHandler(dbContext, new TestCurrentUserService(Guid.NewGuid()), notifier);

		var result = await handler.Handle(Command(nadeId), CancellationToken.None);

		Assert.Equal("Nades.NotYourEntry", result.FirstError.Code);
		Assert.Equal("Mid smoke", (await dbContext.NadeEntries.SingleAsync()).Title);
		Assert.Empty(notifier.Topics);
	}

	[Fact]
	public async Task Should_return_not_found_for_an_unknown_nade()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var handler = new UpdateNadeHandler(dbContext, new TestCurrentUserService(_authorId), new TestRealtimeNotifier());

		var result = await handler.Handle(Command(Guid.NewGuid()), CancellationToken.None);

		Assert.Equal("Nades.NotFound", result.FirstError.Code);
	}

	#endregion

	#region Private Methods

	private static UpdateNadeCommand Command(Guid nadeId) =>
		new(nadeId, GrenadeType.Flash, "Window flash", MapSide.CT, "Run and throw", null);

	private async Task<Guid> SeedNadeAsync(TestApplicationDbContext dbContext)
	{
		var nade = new NadeEntry
		{
			Id = Guid.NewGuid(),
			MapName = MapName.Mirage,
			Type = GrenadeType.Smoke,
			Title = "Mid smoke",
			YoutubeUrl = "https://youtu.be/abc",
			LandingX = 0.4f,
			LandingY = 0.6f,
			CreatedByUserId = _authorId,
			CreatedAtUtc = DateTime.UtcNow
		};

		dbContext.NadeEntries.Add(nade);
		await dbContext.SaveChangesAsync(CancellationToken.None);

		return nade.Id;
	}

	#endregion
}
