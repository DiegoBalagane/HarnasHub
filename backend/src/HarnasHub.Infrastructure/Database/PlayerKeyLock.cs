#region Usings

using HarnasHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Infrastructure.Database;

/// <summary><see cref="IPlayerKeyLock"/> as a PostgreSQL advisory lock on a context of its own, apart from whatever the
/// request is saving.</summary>
public class PlayerKeyLock(IServiceScopeFactory scopeFactory) : IPlayerKeyLock
{
	#region Private Fields

	// Differs from the pro benchmark lock's key.
	private const long Key = 0x48485F504B4559;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken)
	{
		var scope = scopeFactory.CreateAsyncScope();
		IDbContextTransaction? transaction = null;
		try
		{
			transaction = await AdvisoryLock.TryAcquireAsync(
				scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), Key, AdvisoryLock.DefaultWaitLimit,
				cancellationToken);
		}
		finally
		{
			if (transaction is null)
			{
				await scope.DisposeAsync();
			}
		}

		return transaction is null
			? throw new TimeoutException("Inna instancja zbyt długo tworzy klucz graczy.")
			: new Held(scope, transaction);
	}

	#endregion

	#region Private Types

	private sealed class Held(AsyncServiceScope scope, IDbContextTransaction transaction) : IAsyncDisposable
	{
		public async ValueTask DisposeAsync()
		{
			// Nothing was written, so ending the transaction is all the release takes.
			await transaction.DisposeAsync();
			await scope.DisposeAsync();
		}
	}

	#endregion
}
