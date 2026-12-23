#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

#endregion

namespace HarnasHub.InsightEval;

/// <summary>Which matches may be used for tuning; fixed when the work folder is created.</summary>
public record EvalSplit(IReadOnlyList<string> Dev, IReadOnlyList<string> Holdout, IReadOnlyList<string> Unusable);

/// <summary>One model answer as returned, before validation, so scoring can change without paying again.
/// <paramref name="CostUsd"/> is the worst case when <paramref name="CostKnown"/> is false; such a row is retried.</summary>
public record EvalRow(
	string Match,
	string Config,
	string? ServedModel,
	bool Generated,
	IReadOnlyList<AiFindingDraft> Drafts,
	long InputTokens,
	long OutputTokens,
	decimal CostUsd,
	bool CostKnown,
	DateTime AtUtc);

/// <summary>The judge's opinion on one finding.</summary>
public record JudgeVerdict(string Id, string Verdict, IReadOnlyList<string> Covers, string? Reason);

/// <summary>One judge request and its usable verdicts.</summary>
public record JudgeRow(
	string Match,
	string Judge,
	string? ServedModel,
	IReadOnlyList<JudgeVerdict> Verdicts,
	long InputTokens,
	long OutputTokens,
	decimal CostUsd,
	bool CostKnown,
	DateTime AtUtc);

/// <summary>How often the judge agrees with the coach on whether a finding is accurate.</summary>
public record JudgeAgreement(int Compared, int Agreed, int TooLenient, int TooStrict);

/// <summary>The coach's worksheet; it never names the model that wrote a finding.</summary>
public record ReviewBook(string Instructions, IReadOnlyList<ReviewMatch> Matches);

/// <summary>Findings of all tested configurations for one match, next to what the coach noted.</summary>
public record ReviewMatch(string Match, string? Map, IReadOnlyList<ReviewNote> CoachNotes, IReadOnlyList<ReviewItem> Findings);

/// <summary>A finding the coach added by hand in the app.</summary>
public record ReviewNote(string Id, string Text, int? Importance);

/// <summary>One finding to judge; the coach fills <paramref name="Verdict"/> and <paramref name="Covers"/>.</summary>
public record ReviewItem(
	string Id,
	string Player,
	string Type,
	string Text,
	IReadOnlyList<string> Evidence,
	IReadOnlyList<int> Rounds,
	IReadOnlyList<string> NumbersToCheck,
	string? Verdict,
	IReadOnlyList<string> Covers);

/// <summary>Scores of one configuration; <paramref name="Missed"/> is null until every finding has a verdict.</summary>
public record EvalScore(
	string Config,
	int Matches,
	int Failures,
	int Findings,
	int Judged,
	int JudgedByCoach,
	int Accurate,
	int FabricatedEvidence,
	int FabricatedByReview,
	int WithNumbersToCheck,
	int? Missed,
	int CoachNotes,
	decimal UsdPerMatch);
