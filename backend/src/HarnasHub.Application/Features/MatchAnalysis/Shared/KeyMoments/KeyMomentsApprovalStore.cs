#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

/// <summary>A coach's approval: who, when, which moments the team sees and what they were computed from.</summary>
public record KeyMomentsApproval(Guid ApprovedByUserId, DateTime ApprovedAtUtc, IReadOnlyList<string> MomentIds, string Fingerprint);

/// <summary>Keeps the approval of a match as a small JSON file next to its timeline.</summary>
public static class KeyMomentsApprovalStore
{
	#region Public Methods

	/// <summary>The stored approval, or null when there is none or it cannot be read — never treated as approved then.</summary>
	public static async Task<KeyMomentsApproval?> ReadAsync(
		IFileStorage fileStorage, ILogger logger, Guid matchResultId, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return null;
		}

		try
		{
			await using var stream = await fileStorage.OpenReadAsync(StorageKeys.KeyMomentsApproval(matchResultId), cancellationToken);
			var approval = await JsonSerializer.DeserializeAsync<KeyMomentsApproval>(stream, JsonSerializerOptions.Web, cancellationToken);
			return approval is { MomentIds: not null, Fingerprint: not null } ? approval : null;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Usually just a match nobody has approved: the store reports a missing file as an error.
			logger.LogDebug(ex, "Brak czytelnej akceptacji kluczowych momentów meczu {MatchResultId}", matchResultId);
			return null;
		}
	}

	/// <summary>Writes (or replaces) the approval.</summary>
	public static async Task SaveAsync(
		IFileStorage fileStorage, Guid matchResultId, KeyMomentsApproval approval, CancellationToken cancellationToken)
	{
		using var buffer = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(approval, JsonSerializerOptions.Web));
		await fileStorage.UploadAsync(
			StorageKeys.KeyMomentsApproval(matchResultId), buffer, "application/json", cancellationToken);
	}

	#endregion
}
