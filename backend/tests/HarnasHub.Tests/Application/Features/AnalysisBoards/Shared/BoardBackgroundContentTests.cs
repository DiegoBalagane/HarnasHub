using HarnasHub.Application.Features.AnalysisBoards.CreateBoard;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.AnalysisBoards.Shared;

public class BoardBackgroundContentTests
{
	private const string Key = "analysis-boards/cccccccccccccccccccccccccccccccc";

	[Theory]
	[InlineData("89504E470D0A1A0A0000000D", true)]
	[InlineData("FFD8FFE000104A4649460001", true)]
	[InlineData("474946383961010001000000", true)]
	[InlineData("524946461000000057454250", true)]
	[InlineData("424D36000000000000003600", true)]
	[InlineData("524946461000000057415645", false)]
	[InlineData("3C68746D6C3E3C736372697074", false)]
	[InlineData("3C737667206F6E6C6F61643D", false)]
	[InlineData("", false)]
	public async Task Should_save_only_a_background_that_starts_like_an_image(string bytes, bool isImage)
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var fileStorage = new TestFileStorage();
		fileStorage.Objects[Key] = Convert.FromHexString(bytes);
		var handler = new CreateBoardHandler(dbContext, new TestCurrentUserService(Guid.NewGuid()), fileStorage, new TestRealtimeNotifier());

		var result = await handler.Handle(new CreateBoardCommand(MapName.Mirage, "Tło", Key, "[]"), CancellationToken.None);

		Assert.Equal(isImage, !result.IsError);
		Assert.Equal(isImage ? 1 : 0, dbContext.AnalysisBoards.Count());
		Assert.Equal(isImage ? [] : [Key], fileStorage.DeletedKeys);
	}
}
