#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Core.Entities;

/// <summary>Index row of one pro demo uploaded for model training. The anonymised timeline lives in object storage under
/// <see cref="TimelineObjectKey"/>; these demos are kept apart from team statistics and opponent reports.</summary>
public class TrainingDemo
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>The demo's map within the pool; null when it was played on a map outside it.</summary>
	public MapName? MapName { get; set; }

	/// <summary>Raw map name from the demo, e.g. "de_mirage".</summary>
	public string? RawMapName { get; set; }

	/// <summary>How many rounds of the demo are usable for training.</summary>
	public int RoundsCount { get; set; }

	/// <summary>When the match was played, as entered by the manager (a demo carries no date).</summary>
	public DateTime PlayedAtUtc { get; set; }

	/// <summary>Where the demo came from, as entered by the manager.</summary>
	public string Source { get; set; } = string.Empty;

	/// <summary>Original name of the uploaded file; null for a demo stored before names were kept.</summary>
	public string? FileName { get; set; }

	/// <summary>Object storage key of the anonymised gzip JSON timeline.</summary>
	public string TimelineObjectKey { get; set; } = string.Empty;

	/// <summary>Version of the demo parser that produced the timeline.</summary>
	public int ParserVersion { get; set; }

	/// <summary>SHA-256 of the uploaded file (unique), so the same file cannot be added twice.</summary>
	public string ContentHash { get; set; } = string.Empty;

	/// <summary>Hash of the game's events (unique), so the same match from another file is recognised.</summary>
	public string GameSignature { get; set; } = string.Empty;

	/// <summary>Hash of the ten players, so matches of one series stay on one side of the train/test split.</summary>
	public string SeriesKey { get; set; } = string.Empty;

	/// <summary>Metrics of the ten players under keyed hashes; null for a map outside the pool or a demo stored before
	/// reference values existed.</summary>
	public string? PlayerMetricsJson { get; set; }

	/// <summary>Team measures of the two teams, without players; null for a map outside the pool, or until a demo stored
	/// earlier is computed.</summary>
	public string? TeamStatsJson { get; set; }

	/// <summary>Version of the measures the demo was computed with; null or older means it still waits.</summary>
	public int? TeamStatsVersion { get; set; }

	/// <summary>Who uploaded the demo.</summary>
	public Guid CreatedByUserId { get; set; }

	/// <summary>When the analysis was stored.</summary>
	public DateTime CreatedAtUtc { get; set; }

	#endregion
}
