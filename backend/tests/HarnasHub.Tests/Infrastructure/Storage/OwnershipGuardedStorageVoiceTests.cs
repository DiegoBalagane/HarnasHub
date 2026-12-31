using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Infrastructure.Storage;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HarnasHub.Tests.Infrastructure.Storage;

public class OwnershipGuardedStorageVoiceTests
{
	#region Public Methods

	[Theory]
	[InlineData(StorageOwnershipState.Owned, false)]
	[InlineData(StorageOwnershipState.SharedBucket, true)]
	public async Task Recordings_of_another_environment_stay(StorageOwnershipState state, bool stays)
	{
		var storage = new TestFileStorage();
		var key = StorageKeys.VoiceTrack(Guid.NewGuid(), Guid.NewGuid());
		storage.Objects[key] = [1];
		var guarded = new OwnershipGuardedStorage(
			storage, new TestStorageOwnership(state), NullLogger<OwnershipGuardedStorage>.Instance);

		await guarded.DeleteAsync(key, CancellationToken.None);

		Assert.Equal(stays, storage.Objects.ContainsKey(key));
	}

	#endregion
}
