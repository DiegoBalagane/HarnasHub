namespace HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

/// <summary>Whether the key moments can be shown. A player only ever gets <see cref="Hidden"/> or <see cref="Ready"/>.</summary>
public enum KeyMomentsStatus
{
	/// <summary>Nothing to show and nothing the caller can do about it.</summary>
	Hidden = 0,
	Ready = 1,

	/// <summary>Our team was not recognised in the demo.</summary>
	TeamUnknown = 2,

	/// <summary>The timeline is too old to carry positions; the demo has to be attached again.</summary>
	NoPositions = 3,

	/// <summary>No round is complete enough to be rated.</summary>
	NoUsableRounds = 4
}

/// <summary>Whether a moment raised or lowered our chance to win the round.</summary>
public enum KeyMomentKind
{
	Loss = 0,
	Gain = 1
}

/// <summary>One moment of a round, described by a template.</summary>
public record KeyMomentDto(string Id, int RoundNumber, KeyMomentKind Kind, string Title, string Detail);

/// <summary>The moments and round summaries the caller may see.</summary>
public record KeyMomentsContentDto(IReadOnlyList<KeyMomentDto> Moments, IReadOnlyList<int> WinnableRounds, string? UntradedSummary);

/// <summary>What only a coach or manager learns: the approval and what it was given for. <paramref name="Fingerprint"/> is
/// sent back when approving, <paramref name="Outdated"/> means an earlier approval no longer applies, and
/// <paramref name="OwnMatchesWarning"/> that the model does worse on our matches than a plain table.</summary>
public record KeyMomentsReviewDto(
	string Fingerprint,
	bool Approved,
	bool Outdated,
	DateTime? ApprovedAtUtc,
	string? ApprovedByName,
	IReadOnlyList<string> HiddenMomentIds,
	bool TestedOnOwnMatches,
	bool OwnMatchesWarning);

/// <summary>Response of the key moments read.</summary>
public record KeyMomentsDto(KeyMomentsStatus Status, KeyMomentsContentDto? Content = null, KeyMomentsReviewDto? Review = null);
