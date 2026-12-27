#region Usings

using HarnasHub.Infrastructure.Security;

#endregion

namespace HarnasHub.Tests.Common;

/// <summary>Stub <see cref="IPlayerKeyLock"/> that counts acquisitions and releases.</summary>
public class TestPlayerKeyLock : IPlayerKeyLock, IAsyncDisposable
{
	#region Public Properties

	/// <summary>Times the lock was taken.</summary>
	public int Acquired { get; private set; }

	/// <summary>Times it was released.</summary>
	public int Released { get; private set; }

	/// <summary>Runs when the lock is taken, standing in for what another instance did during the wait.</summary>
	public Action? OnAcquire { get; set; }

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken)
	{
		Acquired++;
		OnAcquire?.Invoke();
		return Task.FromResult<IAsyncDisposable>(this);
	}

	/// <inheritdoc />
	public ValueTask DisposeAsync()
	{
		Released++;
		return ValueTask.CompletedTask;
	}

	#endregion
}
