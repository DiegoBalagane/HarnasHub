namespace HarnasHub.Infrastructure.Security;

/// <summary>Lets only one application instance at a time create the player key.</summary>
public interface IPlayerKeyLock
{
	#region Public Methods

	/// <summary>Waits for the lock; disposing the result releases it. Throws <see cref="TimeoutException"/> when another
	/// holder keeps it longer than the wait limit.</summary>
	Task<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken);

	#endregion
}
