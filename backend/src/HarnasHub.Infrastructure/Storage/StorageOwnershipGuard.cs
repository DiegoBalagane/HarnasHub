#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.Storage;

/// <summary><see cref="IStorageOwnership"/> kept in the bucket itself: every database writes a marker under
/// <see cref="MarkerPrefix"/>, and deleting is allowed only while ours is the only one. Markers never expire, because a
/// sleeping environment still owns its files.</summary>
public sealed class StorageOwnershipGuard(
	IFileStorage storage,
	IDatabaseIdentityProvider identityProvider,
	IServiceScopeFactory scopeFactory,
	ILogger<StorageOwnershipGuard> logger) : IStorageOwnership
{
	#region Public Fields

	/// <summary>Prefix of the markers; no sweep touches it.</summary>
	public const string MarkerPrefix = "system/owners/";

	#endregion

	#region Private Fields

	private const string MatchPrefix = "matches/";
	private readonly SemaphoreSlim _gate = new(1, 1);

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<StorageOwnershipState> CheckAsync(CancellationToken cancellationToken) =>
		GuardedAsync(EvaluateAsync, cancellationToken);

	/// <inheritdoc />
	public Task<StorageOwnershipState> ClaimAsync(CancellationToken cancellationToken) =>
		GuardedAsync(async (identity, ct) =>
		{
			var own = MarkerKey(identity);
			await WriteAsync(own, new Marker(identity.LogPosition, false), ct);

			foreach (var other in (await storage.ListKeysAsync(MarkerPrefix, ct)).Where(key => key != own))
			{
				await storage.DeleteAsync(other, ct);
			}

			logger.LogWarning("Magazyn plików został ręcznie przypisany do tej bazy");
			return await EvaluateAsync(identity, ct);
		}, cancellationToken);

	#endregion

	#region Private Methods

	private static string MarkerKey(DatabaseIdentity identity) => $"{MarkerPrefix}{identity.Id}.json";

	private async Task<StorageOwnershipState> GuardedAsync(
		Func<DatabaseIdentity, CancellationToken, Task<StorageOwnershipState>> action, CancellationToken cancellationToken)
	{
		if (!storage.IsConfigured)
		{
			return StorageOwnershipState.NotConfigured;
		}

		await _gate.WaitAsync(cancellationToken);
		try
		{
			return await action(await identityProvider.GetAsync(cancellationToken), cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
		{
			logger.LogWarning(ex, "Nie udało się sprawdzić właściciela magazynu plików");
			return StorageOwnershipState.Unverified;
		}
		finally
		{
			_gate.Release();
		}
	}

	private async Task<StorageOwnershipState> EvaluateAsync(DatabaseIdentity identity, CancellationToken cancellationToken)
	{
		var own = MarkerKey(identity);
		var markers = await storage.ListKeysAsync(MarkerPrefix, cancellationToken);
		var registered = markers.Contains(own);
		var shared = markers.Any(key => key != own);

		if (registered)
		{
			var marker = await ReadAsync(own, cancellationToken);
			if (marker.Suspended || marker.LogPosition > identity.LogPosition)
			{
				// Stays suspended: the log position would soon catch up and hide the restore.
				await WriteAsync(own, marker with { Suspended = true }, cancellationToken);
				return StorageOwnershipState.RestoredDatabase;
			}
		}
		else if (!shared && await HoldsUnknownMatchesAsync(cancellationToken))
		{
			// Not registering keeps the environment those files belong to free to claim the bucket.
			return StorageOwnershipState.UnknownFiles;
		}

		if (!registered || !shared)
		{
			await WriteAsync(own, new Marker(identity.LogPosition, false), cancellationToken);
		}

		// Read again after writing, so of two databases starting at once at least one sees the other.
		return (await storage.ListKeysAsync(MarkerPrefix, cancellationToken)).Any(key => key != own)
			? StorageOwnershipState.SharedBucket
			: StorageOwnershipState.Owned;
	}

	private async Task<bool> HoldsUnknownMatchesAsync(CancellationToken cancellationToken)
	{
		var stored = (await storage.ListKeysAsync(MatchPrefix, cancellationToken))
			.Select(key => key.Split('/'))
			.Where(parts => parts.Length > 2 && Guid.TryParse(parts[1], out _))
			.Select(parts => Guid.Parse(parts[1]))
			.ToHashSet();
		if (stored.Count == 0)
		{
			return false;
		}

		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		var known = await dbContext.MatchResults.Where(m => stored.Contains(m.Id)).CountAsync(cancellationToken);

		return known < stored.Count;
	}

	private async Task<Marker> ReadAsync(string key, CancellationToken cancellationToken)
	{
		await using var stream = await storage.OpenReadAsync(key, cancellationToken);

		return await JsonSerializer.DeserializeAsync<Marker>(stream, JsonSerializerOptions.Web, cancellationToken)
			?? throw new InvalidDataException($"Pusty znacznik magazynu {key}.");
	}

	private async Task WriteAsync(string key, Marker marker, CancellationToken cancellationToken)
	{
		using var content = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(marker, JsonSerializerOptions.Web));
		await storage.UploadAsync(key, content, "application/json", cancellationToken);
	}

	private sealed record Marker(long LogPosition, bool Suspended);

	#endregion
}
