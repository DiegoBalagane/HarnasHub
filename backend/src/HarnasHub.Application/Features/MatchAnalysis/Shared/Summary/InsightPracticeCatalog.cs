#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Summary;

/// <summary>A drill for a problem; insights sharing a <paramref name="Topic"/> lead to one exercise.</summary>
public record InsightPractice(string Topic, string Title, string Exercise);

/// <summary>The exercises behind the measures that can come out worse than pro teams in one match.</summary>
public static class InsightPracticeCatalog
{
	#region Public Methods

	/// <summary>The exercise for an insight code like "full-buy-t", or null when the type has none.</summary>
	public static InsightPractice? Find(string code) =>
		Measure(code) is { RatedInMatch: true } measure && ProInsightTexts.Exercise(measure.Code) is { } exercise
			? new InsightPractice(measure.Code, measure.Title, exercise)
			: null;

	/// <summary>Whether the code is about how we play rather than about won rounds.</summary>
	public static bool IsBehaviour(string code) => Measure(code)?.Behaviour == true;

	#endregion

	#region Private Methods

	// The code of a comparison is the measure's code and the side.
	private static TeamMeasure? Measure(string code)
	{
		var side = code.EndsWith("-t", StringComparison.Ordinal) ? 2 : code.EndsWith("-ct", StringComparison.Ordinal) ? 3 : 0;

		return side == 0 ? null : TeamMeasures.Find(code[..^side]);
	}

	#endregion
}
