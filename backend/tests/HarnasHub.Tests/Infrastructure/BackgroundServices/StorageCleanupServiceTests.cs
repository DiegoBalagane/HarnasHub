using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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
		var videoId = Guid.NewGuid();
		var usedVideo = StorageKeys.NadeVideo(videoId);
		var usedPoster = StorageKeys.NadePoster(videoId);
		var oldVideo = StorageKeys.NadeVideo(Guid.NewGuid());
		var freshVideo = StorageKeys.NadeVideo(Guid.NewGuid());

		var storage = new TestFileStorage();
		foreach (var key in new[] { oldDemo, freshDemo, awaitedDemo, oldImage, freshImage, usedImage, matchTimeline, usedVideo, usedPoster, oldVideo, freshVideo })
		{
			storage.Objects[key] = [1];
			storage.ModifiedUtc[key] = now - (key == freshDemo || key == freshImage || key == freshVideo ? TimeSpan.FromHours(23) : TimeSpan.FromHours(25));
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
		db.NadeEntries.Add(new NadeEntry { Id = Guid.NewGuid(), Title = "T", VideoId = videoId });
		await db.SaveChangesAsync(CancellationToken.None);

		var scopes = new ServiceCollection().AddSingleton<IApplicationDbContext>(db).BuildServiceProvider()
			.GetRequiredService<IServiceScopeFactory>();
		var service = new StorageCleanupService(
			storage, new TestStorageOwnership(), scopes, Options.Create(new VoiceRecordingSettings()), NullLogger<StorageCleanupService>.Instance);

		await service.SweepAsync(now, CancellationToken.None);

		Assert.Equal(
			new[] { awaitedDemo, freshDemo, freshImage, matchTimeline, usedImage, usedVideo, usedPoster, freshVideo }.Order(StringComparer.Ordinal),
			storage.Objects.Keys.Order(StringComparer.Ordinal));
	}

	[Fact]
	public async Task Removes_recordings_after_thirty_days_unless_kept_or_undeletable()
	{
		var now = DateTime.UtcNow;
		var storage = new TestFileStorage();
		await using var db = TestApplicationDbContext.Create();
		var old = AddRecording(db, storage, now.AddDays(-31));
		var kept = AddRecording(db, storage, now.AddDays(-31), keepForever: true);
		var fresh = AddRecording(db, storage, now.AddDays(-29));
		var undeletable = AddRecording(db, storage, now.AddDays(-31));
		storage.UndeletablePrefix = StorageKeys.VoiceRecordingPrefix(undeletable);
		await db.SaveChangesAsync(CancellationToken.None);
		var scopes = new ServiceCollection().AddSingleton<IApplicationDbContext>(db).BuildServiceProvider()
			.GetRequiredService<IServiceScopeFactory>();
		var service = new StorageCleanupService(
			storage, new TestStorageOwnership(), scopes, Options.Create(new VoiceRecordingSettings()),
			NullLogger<StorageCleanupService>.Instance);

		await service.SweepAsync(now, CancellationToken.None);

		Guid[] left = [kept, fresh, undeletable];
		Assert.DoesNotContain(old, db.VoiceRecordings.Select(r => r.Id));
		Assert.Equal(left.Order(), db.VoiceRecordings.Select(r => r.Id).ToList().Order());
		Assert.Equal(left.Order(), db.VoiceTracks.Select(t => t.RecordingId).ToList().Order());
		Assert.Equal(3, storage.Objects.Count);
		Assert.DoesNotContain(storage.Objects.Keys, key => key.StartsWith(StorageKeys.VoiceRecordingPrefix(old), StringComparison.Ordinal));
	}

	#endregion

	#region Private Methods

	private static Guid AddRecording(TestApplicationDbContext db, TestFileStorage storage, DateTime endedAtUtc, bool keepForever = false)
	{
		var recording = new VoiceRecording
		{
			Id = Guid.NewGuid(),
			Status = VoiceRecordingStatus.Ready,
			StartedAtUtc = endedAtUtc.AddHours(-1),
			EndedAtUtc = endedAtUtc,
			KeepForever = keepForever
		};
		var track = new VoiceTrack { Id = Guid.NewGuid(), RecordingId = recording.Id, SpeakerId = Guid.NewGuid() };
		track.ObjectKey = StorageKeys.VoiceTrack(recording.Id, track.Id);
		storage.Objects[track.ObjectKey] = [1];
		db.VoiceRecordings.Add(recording);
		db.VoiceTracks.Add(track);

		return recording.Id;
	}

	private static string Key(string prefix, char fill) => $"{prefix}/{new string(fill, 32)}";

	#endregion
}
