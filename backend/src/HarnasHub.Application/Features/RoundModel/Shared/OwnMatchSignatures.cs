#region Usings

using System.Collections.Concurrent;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary><see cref="RoundModelKeys.GameSignature"/> of our stored match timelines. The database holds no signature for
/// them, so it is computed from the file once per process and remembered until the demo is replaced.</summary>
public static class OwnMatchSignatures
{
	#region Private Fields

	private static readonly ConcurrentDictionary<(Guid AnalysisId, DateTime StoredAtUtc), string> Known = new();

	#endregion

	#region Public Methods

	/// <summary>The signature of one timeline, or null when its file cannot be read.</summary>
	public static async Task<string?> GetAsync(
		IFileStorage fileStorage, Guid analysisId, string objectKey, DateTime storedAtUtc, CancellationToken cancellationToken)
	{
		if (Known.TryGetValue((analysisId, storedAtUtc), out var known))
		{
			return known;
		}

		try
		{
			// Read past TimelineMemoryCache, so a sweep over every match does not push out the ones being viewed.
			await using var stream = await fileStorage.OpenReadAsync(objectKey, cancellationToken);
			var stored = await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken);
			return Known[(analysisId, storedAtUtc)] = RoundModelKeys.GameSignature(stored.Timeline);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return null;
		}
	}

	#endregion
}
