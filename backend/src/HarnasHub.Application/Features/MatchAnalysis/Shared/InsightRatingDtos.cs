#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>One saved piece of coach feedback; <paramref name="InsightCode"/> is null for a finding the rules missed.
/// <paramref name="IsMine"/> marks the caller's own entries, <paramref name="IsShared"/> a finding the players can read.</summary>
public record InsightRatingDto(
	Guid Id,
	string? InsightCode,
	InsightVerdict? Verdict,
	int? Importance,
	string? Comment,
	bool IsMine,
	bool IsShared = false)
{
	/// <summary>Maps an entity for the given caller.</summary>
	public static InsightRatingDto From(MatchInsightRating rating, Guid currentUserId, bool isShared = false) =>
		new(rating.Id, rating.InsightCode, rating.Verdict, rating.Importance, rating.Comment,
			rating.RatedByUserId == currentUserId, isShared);
}

/// <summary>Limits shared by the feedback validators.</summary>
public static class InsightRatingLimits
{
	/// <summary>Longest comment or added finding.</summary>
	public const int MaxTextLength = 1000;

	/// <summary>Lowest importance.</summary>
	public const int MinImportance = 1;

	/// <summary>Highest importance.</summary>
	public const int MaxImportance = 3;
}
