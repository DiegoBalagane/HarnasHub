#region Usings

using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.UploadNadeVideo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.UploadNadeVideo;

/// <summary>Permission, team limit, replacement and failure handling of a video upload.</summary>
public class UploadNadeVideoHandlerTests
{
	#region Private Fields

	private readonly Guid _authorId = Guid.NewGuid();
	private readonly TestFileStorage _storage = new();
	private readonly TestRealtimeNotifier _notifier = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Stores_both_objects_under_a_server_chosen_id()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);

		var result = await Handler(db).Handle(Command(entry.Id), CancellationToken.None);

		Assert.False(result.IsError);
		var videoId = Assert.NotNull(entry.VideoId);
		Assert.Equal(
			[StorageKeys.NadePoster(videoId), StorageKeys.NadeVideo(videoId)],
			_storage.Objects.Keys.Order(StringComparer.Ordinal));
		Assert.Equal(10_000, result.Value.VideoDurationMs);
		Assert.Equal(new TestMp4().Build().Length + TestMp4.Jpeg().Length, entry.VideoSizeBytes);
		Assert.Equal(["nades"], _notifier.Topics);
	}

	[Fact]
	public async Task Replacing_removes_only_the_previous_objects()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);
		await Handler(db).Handle(Command(entry.Id), CancellationToken.None);
		var old = entry.VideoId!.Value;
		_storage.Objects["nade-videos/someone-else.mp4"] = [1];

		await Handler(db).Handle(Command(entry.Id), CancellationToken.None);

		Assert.NotEqual(old, entry.VideoId);
		Assert.Equal([StorageKeys.NadeVideo(old), StorageKeys.NadePoster(old)], _storage.DeletedKeys);
		Assert.Equal(3, _storage.Objects.Count);
	}

	[Fact]
	public async Task A_teammate_cannot_put_a_video_on_someone_elses_entry()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);

		var result = await Handler(db, Guid.NewGuid()).Handle(Command(entry.Id), CancellationToken.None);

		Assert.Equal("Nades.NotYourEntry", result.FirstError.Code);
		Assert.Empty(_storage.Objects);
	}

	[Fact]
	public async Task The_team_limit_counts_other_films_but_not_the_replaced_one()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);
		var other = await SeedAsync(db);
		var limit = 1L * 1024 * 1024;
		entry.VideoId = Guid.NewGuid();
		entry.VideoSizeBytes = limit;
		await db.SaveChangesAsync();

		var replacing = await Handler(db, limitMb: 1).Handle(Command(entry.Id), CancellationToken.None);
		Assert.False(replacing.IsError);

		entry.VideoSizeBytes = limit - 10;
		await db.SaveChangesAsync();
		var overflowing = await Handler(db, limitMb: 1).Handle(Command(other.Id), CancellationToken.None);

		Assert.Equal("Nades.TeamVideoLimit", overflowing.FirstError.Code);
		Assert.Null(other.VideoId);
	}

	[Fact]
	public async Task An_invalid_file_stores_nothing()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);

		var video = await Handler(db).Handle(
			Command(entry.Id) with { Video = new TestMp4 { Audio = true }.Build() }, CancellationToken.None);
		var poster = await Handler(db).Handle(Command(entry.Id) with { Poster = TestMp4.Jpeg(0xE1) }, CancellationToken.None);
		var huge = await Handler(db).Handle(
			Command(entry.Id) with { Video = new byte[UploadLimits.MaxNadeVideoBytes + 1] }, CancellationToken.None);

		Assert.Equal("Nades.InvalidVideo", video.FirstError.Code);
		Assert.Equal("Nades.InvalidPoster", poster.FirstError.Code);
		Assert.Equal("Nades.InvalidVideo", huge.FirstError.Code);
		Assert.Empty(_storage.Objects);
	}

	[Fact]
	public async Task A_storage_failure_keeps_the_previous_video()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);
		await Handler(db).Handle(Command(entry.Id), CancellationToken.None);
		var old = entry.VideoId;
		_storage.ThrowOnUpload = new IOException("down");

		var result = await Handler(db).Handle(Command(entry.Id), CancellationToken.None);

		Assert.Equal("Nades.VideoUploadFailed", result.FirstError.Code);
		Assert.Equal(old, entry.VideoId);
		Assert.Equal(2, _storage.Objects.Count);
	}

	[Fact]
	public async Task A_database_failure_removes_the_new_objects()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);
		// The row disappears between the read and the save, as when the entry is deleted meanwhile.
		var storage = new DeletingStorage(_storage, async () =>
		{
			await using var other = db.CreateSibling();
			other.NadeEntries.Remove(await other.NadeEntries.SingleAsync());
			await other.SaveChangesAsync();
		});
		var handler = new UploadNadeVideoHandler(db, new TestCurrentUserService(_authorId), _notifier, storage,
			Options.Create(new NadeVideoOptions()), NullLogger<UploadNadeVideoHandler>.Instance);

		var result = await handler.Handle(Command(entry.Id), CancellationToken.None);

		Assert.Equal("Nades.VideoUploadFailed", result.FirstError.Code);
		Assert.Empty(_storage.Objects);
		Assert.Empty(_notifier.Topics);
	}

	[Fact]
	public async Task Without_storage_the_upload_is_refused_politely()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);
		var handler = new UploadNadeVideoHandler(db, new TestCurrentUserService(_authorId), _notifier,
			new TestFileStorage(isConfigured: false), Options.Create(new NadeVideoOptions()),
			NullLogger<UploadNadeVideoHandler>.Instance);

		var result = await handler.Handle(Command(entry.Id), CancellationToken.None);

		Assert.Equal("Nades.StorageUnavailable", result.FirstError.Code);
	}

	#endregion

	#region Private Methods

	private UploadNadeVideoHandler Handler(TestApplicationDbContext db, Guid? userId = null, int limitMb = 2048) =>
		new(db, new TestCurrentUserService(userId ?? _authorId), _notifier, _storage,
			Options.Create(new NadeVideoOptions { TeamLimitMb = limitMb }), NullLogger<UploadNadeVideoHandler>.Instance);

	private static UploadNadeVideoCommand Command(Guid nadeId) => new(nadeId, new TestMp4().Build(), TestMp4.Jpeg());

	private async Task<NadeEntry> SeedAsync(TestApplicationDbContext db)
	{
		var entry = new NadeEntry
		{
			Id = Guid.NewGuid(),
			MapName = MapName.Mirage,
			Type = GrenadeType.Smoke,
			Title = "Mid smoke",
			CreatedByUserId = _authorId
		};
		db.NadeEntries.Add(entry);
		await db.SaveChangesAsync();
		return entry;
	}

	#endregion
}
