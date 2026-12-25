using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.BackgroundServices;

public class StorageCleanupServiceTests
{
	#region Public Methods

	[Fact]
	public async Task Removes_only_old_objects_nobody_uses()
	{
		var now = DateTime.UtcNow;
		var oldDemo = Key("demos", 'a');
		var freshDemo = Key("demos", 'b');
		var awaitedDemo = Key("demos", 'c');
		var oldImage = Key("analysis-boards", 'd');
		var freshImage = Key("analysis-boards", 'e');
		var usedImage = Key("analysis-boards", 'f');
		var matchTimeline = "matches/1/timeline.json.gz";

		var storage = new TestFileStorage();
		foreach (var key in new[] { oldDemo, freshDemo, awaitedDemo, oldImage, freshImage, usedImage, matchTimeline })
		{
			storage.Objects[key] = [1];
			storage.ModifiedUtc[key] = now - (key == freshDemo || key == freshImage ? TimeSpan.FromHours(23) : TimeSpan.FromHours(25));
		}

		await using var db = TestApplicationDbContext.Create();
		db.BackgroundJobs.Add(new BackgroundJob
		{
			Id = Guid.NewGuid(),
			Kind = "k",
			Status = BackgroundJobStatus.Running,
			PayloadJson = $"{{\"objectKey\":\"{awaitedDemo}\"}}",
			CreatedAtUtc = now
		});
		db.AnalysisBoards.Add(new AnalysisBoard { Id = Guid.NewGuid(), Title = "T", StrokesJson = "[]", BackgroundImageObjectKey = usedImage });
		await db.SaveChangesAsync(CancellationToken.None);

		var scopes = new ServiceCollection().AddSingleton<IApplicationDbContext>(db).BuildServiceProvider()
			.GetRequiredService<IServiceScopeFactory>();
		var service = new StorageCleanupService(storage, scopes, NullLogger<StorageCleanupService>.Instance);

		await service.SweepAsync(now, CancellationToken.None);

		Assert.Equal(
			new[] { awaitedDemo, freshDemo, freshImage, matchTimeline, usedImage }.Order(StringComparer.Ordinal),
			storage.Objects.Keys.Order(StringComparer.Ordinal));
	}

	#endregion

	#region Private Methods

	private static string Key(string prefix, char fill) => $"{prefix}/{new string(fill, 32)}";

	#endregion
}
