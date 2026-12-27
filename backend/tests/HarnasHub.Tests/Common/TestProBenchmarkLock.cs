#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Tests.Common;

/// <summary>Stub <see cref="IProBenchmarkLock"/> that counts acquisitions and commits; the in-memory database has no
/// transactions, so it locks and rolls back nothing.</summary>
public class TestProBenchmarkLock : IProBenchmarkLock
{
	#region Public Properties

	/// <summary>Times the lock was taken.</summary>
	public int Acquired { get; private set; }

	/// <summary>Times a holder committed.</summary>
	public int Committed { get; private set; }

	/// <summary>Times a holder was disposed, committed or not.</summary>
	public int Released { get; private set; }

	/// <summary>Runs when the lock is taken, to look at what is stored at that moment.</summary>
	public Action? OnAcquire { get; set; }

	/// <summary>Runs on commit, to look at what is stored at that moment.</summary>
	public Action? OnCommit { get; set; }

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<IProBenchmarkTransaction> AcquireAsync(CancellationToken cancellationToken)
	{
		Acquired++;
		OnAcquire?.Invoke();
		return Task.FromResult<IProBenchmarkTransaction>(new Held(this));
	}

	#endregion

	#region Private Types

	private sealed class Held(TestProBenchmarkLock owner) : IProBenchmarkTransaction
	{
		public Task CommitAsync()
		{
			owner.Committed++;
			owner.OnCommit?.Invoke();
			return Task.CompletedTask;
		}

		public ValueTask DisposeAsync()
		{
			owner.Released++;
			return ValueTask.CompletedTask;
		}
	}

	#endregion
}
