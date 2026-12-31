using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Infrastructure.Storage;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.BackgroundServices;

public class SharedBucketTests
{
	#region Private Fields

	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_sweep_keeps_match_files_and_videos_of_another_environment()
	{
		var foreignVideo = AddVideo();
		AddMatchFile(Guid.NewGuid());
		await using var db = TestApplicationDbContext.Create();
		var environment = Environment(db, "staging");

		await environment.SweepAsync();

		Assert.Contains(foreignVideo, _storage.Objects.Keys);
		Assert.Equal(StorageOwnershipState.UnknownFiles, await environment.Guard.CheckAsync(CancellationToken.None));
		Assert.DoesNotContain(_storage.Objects.Keys, key => key.StartsWith(StorageOwnershipGuard.MarkerPrefix, StringComparison.Ordinal));
	}

	[Fact]
	public async Task An_unmarked_bucket_matching_the_database_is_claimed_and_swept()
	{
		await using var db = TestApplicationDbContext.Create();
		var matchId = await AddMatchAsync(db);
		AddMatchFile(matchId);
		var orphan = AddVideo();

		await Environment(db, "production").SweepAsync();

		Assert.DoesNotContain(orphan, _storage.Objects.Keys);
	}

	[Fact]
	public async Task Two_environments_on_one_bucket_delete_nothing_after_the_second_registers()
	{
		await using var productionDb = TestApplicationDbContext.Create();
		await using var stagingDb = TestApplicationDbContext.Create();
		var production = Environment(productionDb, "production");
		var staging = Environment(stagingDb, "staging");
		await production.SweepAsync();
		await staging.SweepAsync();
		var video = AddVideo();

		await production.SweepAsync();
		await staging.SweepAsync();

		Assert.Contains(video, _storage.Objects.Keys);
		Assert.Equal(StorageOwnershipState.SharedBucket, await production.Guard.CheckAsync(CancellationToken.None));
		Assert.Equal(StorageOwnershipState.SharedBucket, await staging.Guard.CheckAsync(CancellationToken.None));
	}

	[Fact]
	public async Task A_claim_holds_only_while_the_other_environment_stays_away()
	{
		await using var oldDb = TestApplicationDbContext.Create();
		await using var newDb = TestApplicationDbContext.Create();
		var old = Environment(oldDb, "before-restore");
		var current = Environment(newDb, "after-restore");
		await old.SweepAsync();

		Assert.Equal(StorageOwnershipState.SharedBucket, await current.Guard.CheckAsync(CancellationToken.None));
		Assert.Equal(StorageOwnershipState.Owned, await current.Guard.ClaimAsync(CancellationToken.None));
		Assert.Equal(StorageOwnershipState.SharedBucket, await old.Guard.CheckAsync(CancellationToken.None));
		Assert.Equal(StorageOwnershipState.SharedBucket, await current.Guard.CheckAsync(CancellationToken.None));
	}

	[Fact]
	public async Task A_database_restored_from_a_snapshot_stays_suspended_until_claimed()
	{
		await using var db = TestApplicationDbContext.Create();
		var identity = new StubIdentity("production", 1000);
		var environment = Environment(db, identity);
		await environment.SweepAsync();

		identity.LogPosition = 500;
		var video = AddVideo();
		await environment.SweepAsync();
		identity.LogPosition = 5000;
		await environment.SweepAsync();

		Assert.Contains(video, _storage.Objects.Keys);
		Assert.Equal(StorageOwnershipState.RestoredDatabase, await environment.Guard.CheckAsync(CancellationToken.None));
		Assert.Equal(StorageOwnershipState.Owned, await environment.Guard.ClaimAsync(CancellationToken.None));
	}

	[Fact]
	public async Task A_marker_that_cannot_be_read_deletes_nothing()
	{
		await using var db = TestApplicationDbContext.Create();
		var environment = Environment(db, "production");
		await environment.SweepAsync();
		var video = AddVideo();
		var marker = _storage.Objects.Keys.Single(key => key.StartsWith(StorageOwnershipGuard.MarkerPrefix, StringComparison.Ordinal));
		_storage.Objects[marker] = [0x7B];

		await environment.SweepAsync();

		Assert.Contains(video, _storage.Objects.Keys);
		Assert.Equal(StorageOwnershipState.Unverified, await environment.Guard.CheckAsync(CancellationToken.None));
	}

	[Fact]
	public async Task Deleting_a_retained_file_is_skipped_unless_the_bucket_is_owned()
	{
		var match = AddMatchFile(Guid.NewGuid());
		var demo = $"{StorageKeys.DemoPrefix}/{Guid.NewGuid():N}";
		_storage.Objects[demo] = [1];
		var guarded = new OwnershipGuardedStorage(
			_storage, new TestStorageOwnership(StorageOwnershipState.SharedBucket), NullLogger<OwnershipGuardedStorage>.Instance);

		await guarded.DeleteAsync(match, CancellationToken.None);
		await guarded.DeleteAsync(demo, CancellationToken.None);

		Assert.Contains(match, _storage.Objects.Keys);
		Assert.DoesNotContain(demo, _storage.Objects.Keys);
	}

	#endregion

	#region Private Methods

	private static async Task<Guid> AddMatchAsync(IApplicationDbContext db)
	{
		var id = Guid.NewGuid();
		db.MatchResults.Add(new MatchResult { Id = id, Opponent = "QA" });
		await db.SaveChangesAsync(CancellationToken.None);
		return id;
	}

	private string AddVideo()
	{
		var key = StorageKeys.NadeVideo(Guid.NewGuid());
		_storage.Objects[key] = [1];
		return key;
	}

	private string AddMatchFile(Guid matchId)
	{
		var key = $"matches/{matchId}/timeline.json.gz";
		_storage.Objects[key] = [1];
		return key;
	}

	private TestEnvironment Environment(IApplicationDbContext db, string name) => Environment(db, new StubIdentity(name, 1000));

	private TestEnvironment Environment(IApplicationDbContext db, StubIdentity identity)
	{
		var scopes = new ServiceCollection().AddSingleton(db).BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
		var guard = new StorageOwnershipGuard(_storage, identity, scopes, NullLogger<StorageOwnershipGuard>.Instance);

		return new TestEnvironment(
			guard, new StorageCleanupService(_storage, guard, scopes, Options.Create(new VoiceRecordingSettings()), NullLogger<StorageCleanupService>.Instance));
	}

	#endregion

	#region Nested Types

	private sealed record TestEnvironment(StorageOwnershipGuard Guard, StorageCleanupService Cleanup)
	{
		public Task SweepAsync() => Cleanup.SweepAsync(DateTime.UtcNow, CancellationToken.None);
	}

	private sealed class StubIdentity(string id, long logPosition) : IDatabaseIdentityProvider
	{
		public long LogPosition { get; set; } = logPosition;

		public Task<DatabaseIdentity> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new DatabaseIdentity(id, LogPosition));
	}

	#endregion
}
