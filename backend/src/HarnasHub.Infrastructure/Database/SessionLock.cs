#region Usings

using Microsoft.Extensions.Logging;
using Npgsql;

#endregion

namespace HarnasHub.Infrastructure.Database;

/// <summary>A PostgreSQL advisory lock held for as long as its own connection lives, for work that only one instance of the
/// app may do. A crash closes the connection and so frees the lock.</summary>
internal sealed class SessionLock : IAsyncDisposable
{
	#region Private Fields

	private const int CommandTimeoutSeconds = 5;
	private readonly NpgsqlConnection _connection;
	private readonly ILogger _logger;

	#endregion

	#region Constructors

	private SessionLock(NpgsqlConnection connection, ILogger logger)
	{
		_connection = connection;
		_logger = logger;
	}

	#endregion

	#region Public Methods

	/// <summary>Takes the lock, or returns null when another instance holds it.</summary>
	public static async Task<SessionLock?> TryAcquireAsync(
		string? connectionString, long key, ILogger logger, CancellationToken cancellationToken)
	{
		// A pooled connection would go back to the pool with the lock still on it.
		var builder = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false, CommandTimeout = CommandTimeoutSeconds };
		var connection = new NpgsqlConnection(builder.ConnectionString);
		var isAcquired = false;
		try
		{
			await connection.OpenAsync(cancellationToken);
			await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock($1)", connection);
			command.Parameters.Add(new NpgsqlParameter { Value = key });
			isAcquired = await command.ExecuteScalarAsync(cancellationToken) is true;

			return isAcquired ? new SessionLock(connection, logger) : null;
		}
		finally
		{
			if (!isAcquired)
			{
				await connection.DisposeAsync();
			}
		}
	}

	/// <summary>Whether the connection, and with it the lock, is still there.</summary>
	public async Task<bool> IsHeldAsync(CancellationToken cancellationToken)
	{
		try
		{
			await using var command = new NpgsqlCommand("SELECT 1", _connection);
			await command.ExecuteScalarAsync(cancellationToken);
			return true;
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			_logger.LogWarning(ex, "Utracono połączenie z bazą, które trzyma blokadę");
			return false;
		}
	}

	/// <summary>Frees the lock.</summary>
	public ValueTask DisposeAsync() => _connection.DisposeAsync();

	#endregion
}
