using HarnasHub.Application.Features.AnalysisBoards.CreateBoard;
using HarnasHub.Application.Features.AnalysisBoards.DeleteBoard;
using HarnasHub.Application.Features.AnalysisBoards.UpdateBoard;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.AnalysisBoards.Shared;

public class BoardBackgroundKeyTests
{
	#region Private Fields

	private const string Key = "analysis-boards/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(null, true)]
	[InlineData(Key, true)]
	[InlineData("", false)]
	[InlineData("matches/11111111-1111-1111-1111-111111111111/timeline.json.gz", false)]
	[InlineData("demos/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", false)]
	[InlineData("analysis-boards/abc", false)]
	public void Validators_accept_only_an_uploaded_background(string? key, bool valid)
	{
		var create = new CreateBoardCommandValidator().Validate(new CreateBoardCommand(MapName.Mirage, "T", key, "[]"));
		var update = new UpdateBoardCommandValidator().Validate(new UpdateBoardCommand(Guid.NewGuid(), "T", key, "[]"));

		Assert.Equal(valid, create.IsValid);
		Assert.Equal(valid, update.IsValid);
	}

	[Fact]
	public async Task Deleting_a_board_keeps_a_background_another_board_uses()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var (first, second) = (Board(Key), Board(Key));
		dbContext.AnalysisBoards.AddRange(first, second);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		await new DeleteBoardHandler(dbContext, storage, new TestRealtimeNotifier()).Handle(new DeleteBoardCommand(first.Id), CancellationToken.None);

		Assert.Empty(storage.DeletedKeys);
	}

	[Fact]
	public async Task Clearing_a_background_keeps_it_when_another_board_uses_it()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var (first, second) = (Board(Key), Board(Key));
		dbContext.AnalysisBoards.AddRange(first, second);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		await new UpdateBoardHandler(dbContext, storage, new TestRealtimeNotifier())
			.Handle(new UpdateBoardCommand(first.Id, "T", null, "[]"), CancellationToken.None);

		Assert.Empty(storage.DeletedKeys);
	}

	[Fact]
	public async Task Deleting_a_board_never_removes_an_object_that_is_not_a_background()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var board = Board("matches/x/timeline.json.gz");
		dbContext.AnalysisBoards.Add(board);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var storage = new TestFileStorage();

		await new DeleteBoardHandler(dbContext, storage, new TestRealtimeNotifier()).Handle(new DeleteBoardCommand(board.Id), CancellationToken.None);

		Assert.Empty(storage.DeletedKeys);
	}

	#endregion

	#region Private Methods

	private static AnalysisBoard Board(string key) => new()
	{
		Id = Guid.NewGuid(),
		MapName = MapName.Mirage,
		Title = "T",
		BackgroundImageObjectKey = key,
		StrokesJson = "[]",
		CreatedByUserId = Guid.NewGuid(),
		CreatedAtUtc = DateTime.UtcNow,
		UpdatedAtUtc = DateTime.UtcNow
	};

	#endregion
}
