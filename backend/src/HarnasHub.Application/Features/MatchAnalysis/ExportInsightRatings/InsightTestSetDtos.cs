#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;

/// <summary>The test set: matches oldest first (so the newest share can be held out), with no ids, dates, opponents or players.</summary>
public record InsightTestSetDto(int FormatVersion, IReadOnlyList<TestSetMatchDto> Matches);

/// <summary>One rated match. <paramref name="Rounds"/> is what the rules read, or null when the timeline couldn't be loaded;
/// <paramref name="AiInput"/> is what the model reads, under pseudonyms drawn for this export, null without a timeline or team.</summary>
public record TestSetMatchDto(
	string Match,
	string? Map,
	IReadOnlyList<TestSetRoundDto>? Rounds,
	AiMatchInput? AiInput,
	IReadOnlyList<TestSetRatingDto> Ratings,
	IReadOnlyList<TestSetFindingDto> Missed);

/// <summary>The fields of one round the insight rules use.</summary>
public record TestSetRoundDto(
	int Number,
	MapSide? OurSide,
	bool? WeWon,
	BuyType? OurBuy,
	BuyType? OpponentBuy,
	bool BombPlanted,
	IReadOnlyList<TestSetOpeningDto> Openings);

/// <summary>An opening duel: whether we won it and our/their player's zone.</summary>
public record TestSetOpeningDto(bool ByUs, string? KillerZone, string? VictimZone);

/// <summary>A verdict on one insight; <paramref name="Rater"/> is a per-export alias and <paramref name="Player"/> the pseudonym
/// from the match's AiInput, set only for a model finding.</summary>
public record TestSetRatingDto(
	string Rater,
	string Code,
	string? Player,
	int RulesVersion,
	string? Tone,
	string? Title,
	string? Detail,
	int? SampleSize,
	InsightVerdict Verdict,
	int? Importance,
	string? Comment);

/// <summary>A finding the rules missed.</summary>
public record TestSetFindingDto(string Rater, int RulesVersion, string Text, int? Importance);
