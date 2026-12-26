#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Which of a match's coach findings the players may read, kept as a small JSON file next to its timeline.
/// Nothing is shared until a coach says so.</summary>
public static class SharedCoachNotesStore
{
	#region Private Fields

	private static readonly SemaphoreSlim Writes = new(1, 1);

	#endregion

	#region Public Methods

	/// <summary>The shared finding ids; empty when there are none or the list cannot be read.</summary>
	public static async Task<IReadOnlySet<Guid>> ReadAsync(
		IFileStorage fileStorage, Guid matchResultId, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return new HashSet<Guid>();
		}

		try
		{
			return await LoadAsync(fileStorage, matchResultId, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return new HashSet<Guid>();
		}
	}

	/// <summary>Shares or withdraws one finding. Throws when the stored list cannot be read, so it is never overwritten blind.</summary>
	public static async Task SetAsync(
		IFileStorage fileStorage, Guid matchResultId, Guid ratingId, bool shared, CancellationToken cancellationToken)
	{
		await Writes.WaitAsync(cancellationToken);
		try
		{
			var key = StorageKeys.SharedCoachNotes(matchResultId);
			var ids = await fileStorage.ExistsAsync(key, cancellationToken)
				? await LoadAsync(fileStorage, matchResultId, cancellationToken)
				: [];
			if (shared ? !ids.Add(ratingId) : !ids.Remove(ratingId))
			{
				return;
			}

			using var buffer = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(ids, JsonSerializerOptions.Web));
			await fileStorage.UploadAsync(key, buffer, "application/json", cancellationToken);
		}
		finally
		{
			Writes.Release();
		}
	}

	#endregion

	#region Private Methods

	private static async Task<HashSet<Guid>> LoadAsync(
		IFileStorage fileStorage, Guid matchResultId, CancellationToken cancellationToken)
	{
		await using var stream = await fileStorage.OpenReadAsync(StorageKeys.SharedCoachNotes(matchResultId), cancellationToken);
		return await JsonSerializer.DeserializeAsync<HashSet<Guid>>(stream, JsonSerializerOptions.Web, cancellationToken) ?? [];
	}

	#endregion
}
