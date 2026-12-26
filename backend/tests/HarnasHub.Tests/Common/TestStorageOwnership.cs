#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Tests.Common;

/// <summary>Stub <see cref="IStorageOwnership"/> that always answers <paramref name="state"/>.</summary>
public class TestStorageOwnership(StorageOwnershipState state = StorageOwnershipState.Owned) : IStorageOwnership
{
	#region Public Methods

	/// <inheritdoc />
	public Task<StorageOwnershipState> CheckAsync(CancellationToken cancellationToken) => Task.FromResult(state);

	/// <inheritdoc />
	public Task<StorageOwnershipState> ClaimAsync(CancellationToken cancellationToken) => Task.FromResult(state);

	#endregion
}
