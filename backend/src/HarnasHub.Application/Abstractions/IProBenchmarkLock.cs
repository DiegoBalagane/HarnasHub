namespace HarnasHub.Application.Abstractions;

/// <summary>Lets only one application instance at a time recalculate the pro reference values.</summary>
public interface IProBenchmarkLock
{
	/// <summary>Waits for the lock and starts the transaction it lives in; hold it from the first read of the pro demos
	/// until <see cref="IProBenchmarkTransaction.CommitAsync"/>. Null when another holder kept it longer than the wait
	/// limit.</summary>
	Task<IProBenchmarkTransaction?> AcquireAsync(CancellationToken cancellationToken);
}

/// <summary>A held pro benchmark lock: disposing it without a commit rolls the changes back.</summary>
public interface IProBenchmarkTransaction : IAsyncDisposable
{
	/// <summary>Commits what was saved and releases the lock; takes no token, so a cancellation can't interrupt it.</summary>
	Task CommitAsync();
}
