#region Usings

using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Nades.DeleteNade;
using HarnasHub.Application.Features.Nades.DeleteNadeVideo;
using HarnasHub.Application.Features.Nades.GetNadePoster;
using HarnasHub.Application.Features.Nades.GetNadeVideo;
using HarnasHub.Application.Features.Nades.GetNadeVideoUsage;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Options;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades;

/// <summary>Reading and removing stored videos.</summary>
public class NadeVideoLifecycleTests
{
	#region Private Fields

	private readonly Guid _authorId = Guid.NewGuid();
	private readonly Guid _videoId = Guid.NewGuid();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Deleting_the_video_keeps_the_entry_and_removes_both_objects()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);

		var result = await new DeleteNadeVideoHandler(db, new TestCurrentUserService(_authorId), new TestRealtimeNotifier(),
			_storage, NullLogger<DeleteNadeVideoHandler>.Instance).Handle(new(entry.Id), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Null(entry.VideoId);
		Assert.Null(entry.VideoSizeBytes);
		Assert.Single(db.NadeEntries);
		Assert.Empty(_storage.Objects);
	}

	[Fact]
	public async Task A_teammate_cannot_delete_someone_elses_video_or_entry()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);
		var stranger = new TestCurrentUserService(Guid.NewGuid());

		var video = await new DeleteNadeVideoHandler(db, stranger, new TestRealtimeNotifier(), _storage,
			NullLogger<DeleteNadeVideoHandler>.Instance).Handle(new(entry.Id), CancellationToken.None);
		var whole = await new DeleteNadeHandler(db, stranger, new TestRealtimeNotifier(), _storage,
			NullLogger<DeleteNadeHandler>.Instance).Handle(new(entry.Id), CancellationToken.None);

		Assert.Equal("Nades.NotYourEntry", video.FirstError.Code);
		Assert.Equal("Nades.NotYourEntry", whole.FirstError.Code);
		Assert.Equal(2, _storage.Objects.Count);
	}

	[Fact]
	public async Task Deleting_the_entry_removes_its_objects()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);

		await new DeleteNadeHandler(db, new TestCurrentUserService(_authorId), new TestRealtimeNotifier(), _storage,
			NullLogger<DeleteNadeHandler>.Instance).Handle(new(entry.Id), CancellationToken.None);

		Assert.Empty(db.NadeEntries);
		Assert.Empty(_storage.Objects);
	}

	[Fact]
	public async Task The_link_is_signed_for_an_hour_and_the_poster_follows_the_video_id()
	{
		await using var db = TestApplicationDbContext.Create();
		var entry = await SeedAsync(db);

		var link = await new GetNadeVideoHandler(db, _storage).Handle(new(entry.Id), CancellationToken.None);
		var poster = new GetNadePosterHandler(db, _storage, NullLogger<GetNadePosterHandler>.Instance);
		var current = await poster.Handle(new(entry.Id, _videoId), CancellationToken.None);
		var replaced = await poster.Handle(new(entry.Id, Guid.NewGuid()), CancellationToken.None);

		Assert.EndsWith(StorageKeys.NadeVideo(_videoId), link.Value.Url);
		Assert.InRange(link.Value.ExpiresAtUtc - DateTime.UtcNow, TimeSpan.FromMinutes(59), TimeSpan.FromMinutes(61));
		Assert.False(current.IsError);
		Assert.Equal("Nades.VideoNotFound", replaced.FirstError.Code);
	}

	[Fact]
	public async Task Usage_sums_every_film()
	{
		await using var db = TestApplicationDbContext.Create();
		await SeedAsync(db);
		await SeedAsync(db);

		var usage = await new GetNadeVideoUsageHandler(db, Options.Create(new NadeVideoOptions { TeamLimitMb = 1 }))
			.Handle(new(), CancellationToken.None);

		Assert.Equal(new NadeVideoUsage(200, 1024 * 1024, 2), usage.Value);
	}

	#endregion

	#region Private Methods

	private async Task<NadeEntry> SeedAsync(TestApplicationDbContext db)
	{
		var entry = new NadeEntry
		{
			Id = Guid.NewGuid(),
			Title = "Mid smoke",
			CreatedByUserId = _authorId,
			VideoId = _videoId,
			VideoSizeBytes = 100
		};
		db.NadeEntries.Add(entry);
		await db.SaveChangesAsync();
		_storage.Objects[StorageKeys.NadeVideo(_videoId)] = [1];
		_storage.Objects[StorageKeys.NadePoster(_videoId)] = [2];
		return entry;
	}

	#endregion
}
