#region Usings

using HarnasHub.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Infrastructure.Storage;

/// <summary>What tells one database from another: <paramref name="Id"/> differs between servers and between databases of
/// one server, and <paramref name="LogPosition"/> only grows, except when the database is restored from a snapshot.</summary>
public record DatabaseIdentity(string Id, long LogPosition);

/// <summary>Reads the <see cref="DatabaseIdentity"/> of the database the app is connected to.</summary>
public interface IDatabaseIdentityProvider
{
	/// <summary>The current identity.</summary>
	Task<DatabaseIdentity> GetAsync(CancellationToken cancellationToken);
}

/// <summary>Takes the identity from PostgreSQL itself, so it needs no table and cannot be copied along with the data.</summary>
public sealed class PostgresDatabaseIdentityProvider(IServiceScopeFactory scopeFactory) : IDatabaseIdentityProvider
{
	#region Private Fields

	private const string Sql = """
		SELECT system_identifier::text || '-' || (SELECT oid FROM pg_database WHERE datname = current_database())::text AS "Id",
			(pg_current_wal_lsn() - '0/0'::pg_lsn)::bigint AS "LogPosition"
		FROM pg_control_system()
		""";

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<DatabaseIdentity> GetAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
		var rows = await dbContext.Database.SqlQueryRaw<DatabaseIdentity>(Sql).ToListAsync(cancellationToken);

		return rows.Single();
	}

	#endregion
}
