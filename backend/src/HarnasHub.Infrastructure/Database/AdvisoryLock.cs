#region Usings

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

#endregion

namespace HarnasHub.Infrastructure.Database;

/// <summary>PostgreSQL transaction-level advisory locks with a wait limit of their own.</summary>
internal static class AdvisoryLock
{
	#region Public Fields

	/// <summary>How long a caller waits for another holder; below Npgsql's 30 s command timeout, so the server's
	/// lock timeout is what ends the wait.</summary>
	public static readonly TimeSpan DefaultWaitLimit = TimeSpan.FromSeconds(20);

	#endregion

	#region Public Methods

	/// <summary>Starts a transaction holding the lock, or returns null when another holder kept it longer than
	/// <paramref name="waitLimit"/>. Disposing the transaction releases the lock.</summary>
	public static async Task<IDbContextTransaction?> TryAcquireAsync(
		DbContext dbContext, long key, TimeSpan waitLimit, CancellationToken cancellationToken)
	{
		var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
		var acquired = false;
		try
		{
			var limit = $"{(long)waitLimit.TotalMilliseconds}ms";
			await dbContext.Database.ExecuteSqlAsync($"SELECT set_config('lock_timeout', {limit}, true)", cancellationToken);
			await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
			// The limit is for this wait only, not for the statements that follow in the transaction.
			await dbContext.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout TO DEFAULT", cancellationToken);
			acquired = true;
			return transaction;
		}
		catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.LockNotAvailable)
		{
			return null;
		}
		finally
		{
			if (!acquired)
			{
				await transaction.DisposeAsync();
			}
		}
	}

	#endregion
}
