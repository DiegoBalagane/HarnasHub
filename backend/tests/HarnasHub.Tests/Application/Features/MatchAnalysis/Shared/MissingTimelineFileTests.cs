using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.Shared;

public class MissingTimelineFileTests
{
	#region Public Methods

	[Fact]
	public async Task Should_tell_a_missing_file_apart_from_a_store_that_failed_to_read_it()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var match = new MatchResult { Id = Guid.NewGuid(), Opponent = "Rywale" };
		var key = MatchTimelineStorage.MatchKey(match.Id);
		dbContext.MatchResults.Add(match);
		dbContext.MatchDemoAnalyses.Add(new MatchDemoAnalysis { Id = Guid.NewGuid(), MatchResultId = match.Id, ObjectKey = key });
		await dbContext.SaveChangesAsync();

		var missing = await LoadAsync(new TestFileStorage(throwOnOpenRead: new IOException("no such key")));
		var broken = new TestFileStorage(throwOnOpenRead: new IOException("timeout"));
		broken.Objects[key] = [1];
		var unavailable = await LoadAsync(broken);

		Assert.Equal(MatchAnalysisErrors.TimelineFileMissing, missing);
		Assert.Equal(MatchAnalysisErrors.TimelineUnavailable, unavailable);

		async Task<ErrorOr.Error> LoadAsync(TestFileStorage storage) =>
			(await MatchTimelineLoader.LoadRawAsync(dbContext, storage, NullLogger.Instance, match.Id, CancellationToken.None)).FirstError;
	}

	#endregion
}
