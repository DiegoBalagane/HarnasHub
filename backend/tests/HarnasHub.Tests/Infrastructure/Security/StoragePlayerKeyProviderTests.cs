#region Usings

using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Infrastructure.Security;

/// <summary>When the player key is created, and that an existing one is never replaced.</summary>
public class StoragePlayerKeyProviderTests
{
	#region Private Fields

	private readonly TestFileStorage _storage = new();
	private readonly TestPlayerKeyLock _lock = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Creates_the_key_once_under_the_lock()
	{
		var provider = Provider();

		var first = await provider.GetHasherAsync(true, CancellationToken.None);
		var second = await provider.GetHasherAsync(true, CancellationToken.None);

		Assert.Equal(first!(1), second!(1));
		Assert.Equal((1, 1), (_lock.Acquired, _lock.Released));
	}

	[Fact]
	public async Task Creates_nothing_and_takes_no_lock_when_creating_is_not_allowed()
	{
		Assert.Null(await Provider().GetHasherAsync(false, CancellationToken.None));
		Assert.Empty(_storage.Objects);
		Assert.Equal(0, _lock.Acquired);
	}

	[Fact]
	public async Task Keeps_the_key_another_instance_created_during_the_wait()
	{
		var theirs = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
		_lock.OnAcquire = () => _storage.Objects[StoragePlayerKeyProvider.ObjectKey] = theirs;

		await Provider().GetHasherAsync(true, CancellationToken.None);

		Assert.Same(theirs, _storage.Objects[StoragePlayerKeyProvider.ObjectKey]);
		Assert.Equal((1, 1), (_lock.Acquired, _lock.Released));
	}

	#endregion

	#region Private Methods

	private StoragePlayerKeyProvider Provider() => new(_storage, _lock);

	#endregion
}
