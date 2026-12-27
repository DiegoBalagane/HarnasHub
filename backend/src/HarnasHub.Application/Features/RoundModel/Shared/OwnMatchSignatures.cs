#region Usings

using System.Collections.Concurrent;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>What the model needs to know about one of our stored timelines: <see cref="RoundModelKeys.GameSignature"/>,
/// the series key, the rounds left after the excluded players and which of them are usable for the model.</summary>
public record OwnMatchInfo(
	string Signature,
	string SeriesKey,
	bool HasPositions,
	IReadOnlyList<DemoTimelineRound> Rounds,
	IReadOnlySet<int> UsableRounds);

/// <summary>Facts about our stored match timelines. The database holds none of them, so they are computed from the file
/// once per process and remembered until the demo is replaced or the excluded players change.</summary>
public static class OwnMatchSignatures
{
	#region Private Fields

	private static readonly ConcurrentDictionary<(Guid AnalysisId, DateTime StoredAtUtc, string Excluded), OwnMatchInfo> Known = new();

	#endregion

	#region Public Methods

	/// <summary>The facts about one timeline, or null when its file cannot be read.</summary>
	public static async Task<OwnMatchInfo?> GetAsync(
		IFileStorage fileStorage,
		Guid analysisId,
		string objectKey,
		DateTime storedAtUtc,
		IReadOnlyCollection<long> excluded,
		CancellationToken cancellationToken)
	{
		var key = (analysisId, storedAtUtc, string.Join(',', excluded.Order()));
		if (Known.TryGetValue(key, out var known))
		{
			return known;
		}

		try
		{
			// Read past TimelineMemoryCache, so a sweep over every match does not push out the ones being viewed.
			await using var stream = await fileStorage.OpenReadAsync(objectKey, cancellationToken);
			var timeline = (await DemoTimelineSerializer.DeserializeAsync(stream, cancellationToken)).Timeline;
			var kept = RoundParticipants.Exclude(timeline, excluded);

			// Keys from the whole stored timeline, as in training; the excluded players only leave the rounds.
			return Known[key] = new OwnMatchInfo(
				RoundModelKeys.GameSignature(timeline),
				RoundModelKeys.SeriesKey(timeline),
				timeline.Positions.Count > 0,
				kept.Rounds,
				RoundStateExtractor.Extract(kept).Select(r => r.RoundNumber).ToHashSet());
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return null;
		}
	}

	#endregion
}
