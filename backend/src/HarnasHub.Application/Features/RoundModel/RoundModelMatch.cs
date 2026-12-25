#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>One match as training input. <paramref name="MatchKey"/> identifies the game by content (the same game
/// uploaded twice gets the same key), <paramref name="SeriesKey"/> the ten players, and <paramref name="IsOwn"/> marks
/// our own matches. None of these reach the model.</summary>
public record RoundModelMatch(
	string MatchKey,
	string SeriesKey,
	DateTime PlayedAtUtc,
	bool IsOwn,
	MapName? Map,
	IReadOnlyList<ExtractedRound> Rounds);
