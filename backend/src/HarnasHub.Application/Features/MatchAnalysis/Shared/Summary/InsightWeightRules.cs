namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>How summary insights are ranked: how strongly the match shows one, times how useful coaches found its type.</summary>
public static class InsightWeightRules
{
	#region Public Fields

	/// <summary>Number of virtual half-and-half verdicts that damp the weight while there are few real ones.</summary>
	public const int Smoothing = 10;

	/// <summary>Number of supporting rounds at which the in-match strength reaches one half.</summary>
	public const int StrengthHalf = 3;

	#endregion

	#region Public Methods

	/// <summary>Weight of an insight type in the open range (0, 2); 1 without ratings.</summary>
	public static double Weight(InsightRatingTally tally) =>
		1 + (double)(tally.Accurate - tally.Inaccurate - tally.Irrelevant) / (tally.Total + Smoothing);

	/// <summary>Ranking score, rounded so that equal scores fall through to the tie-breakers.</summary>
	public static double Score(int rounds, InsightRatingTally tally) =>
		Math.Round((double)rounds / (rounds + StrengthHalf) * Weight(tally), 6);

	#endregion
}
