#region Usings

using HarnasHub.Application.Features.OpponentReport.Shared;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Ai;

/// <summary>Accepts only points whose evidence is in the model input; the numbers shown come from our input, not the model.</summary>
public static class AiOpponentSummaryValidator
{
	#region Public Fields

	/// <summary>Most points kept.</summary>
	public const int MaxPoints = 5;

	/// <summary>Longest accepted point.</summary>
	public const int MaxTextLength = 300;

	#endregion

	#region Public Methods

	/// <summary>Drops points without a metric, citing an unknown one or too long; a point is only as trustworthy as its
	/// weakest metric.</summary>
	public static List<OpponentAiPointDto> Validate(AiOpponentInput input, IReadOnlyList<AiOpponentPointDraft> drafts)
	{
		var metrics = input.Metrics.ToDictionary(m => m.Id);
		var points = new List<OpponentAiPointDto>();

		foreach (var draft in drafts)
		{
			if (points.Count == MaxPoints
				|| string.IsNullOrWhiteSpace(draft.Text) || draft.Text.Trim().Length > MaxTextLength
				|| draft.Metrics is not { Count: > 0 }
				|| draft.Metrics.Any(id => id is null || !metrics.ContainsKey(id)))
			{
				continue;
			}

			var cited = draft.Metrics.Distinct().Select(id => metrics[id]).ToList();
			points.Add(new OpponentAiPointDto(
				draft.Text.Trim(),
				cited.Select(m => new OpponentAiEvidenceDto(m.Id, m.Count, m.Sample)).ToList(),
				TendencyConfidenceOf(cited)));
		}

		return points;
	}

	#endregion

	#region Private Methods

	private static string TendencyConfidenceOf(List<AiOpponentMetric> cited) =>
		cited.Any(m => m.Confidence == "Low") ? "Low" : cited.Any(m => m.Confidence == "Medium") ? "Medium" : "High";

	#endregion
}
