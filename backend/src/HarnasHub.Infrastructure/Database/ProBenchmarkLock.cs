#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

#endregion

namespace HarnasHub.Infrastructure.Database;

/// <summary><see cref="IProBenchmarkLock"/> as a PostgreSQL transaction-level advisory lock on the request's
/// <see cref="ApplicationDbContext"/>; the server releases it on commit, rollback or a lost connection.</summary>
public class ProBenchmarkLock(ApplicationDbContext dbContext) : IProBenchmarkLock
{
	#region Private Fields

	// Any constant works as long as every instance uses the same one and nothing else in this database does.
	private const long Key = 0x48485F50524F42;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<IProBenchmarkTransaction> AcquireAsync(CancellationToken cancellationToken)
	{
		// Read committed (the default): every read after the lock sees what the previous holder committed.
		var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
		try
		{
			await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({Key})", cancellationToken);
		}
		catch
		{
			await transaction.DisposeAsync();
			throw;
		}

		return new Held(transaction);
	}

	#endregion

	#region Private Types

	private sealed class Held(IDbContextTransaction transaction) : IProBenchmarkTransaction
	{
		public Task CommitAsync() => transaction.CommitAsync(CancellationToken.None);

		public ValueTask DisposeAsync() => transaction.DisposeAsync();
	}

	#endregion
}
