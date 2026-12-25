namespace HarnasHub.Core.Entities;

/// <summary>One training run of the round win model: what it learnt, how it did on the test matches and whether it is the
/// version switched on. At most one version is active, enforced by the database.</summary>
public class RoundModelVersion
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>Running number shown to the manager (unique).</summary>
	public int Number { get; set; }

	/// <summary>Feature list version the model was trained on.</summary>
	public int FeatureVersion { get; set; }

	/// <summary>When the training finished.</summary>
	public DateTime CreatedAtUtc { get; set; }

	/// <summary>Who started the training.</summary>
	public Guid CreatedByUserId { get; set; }

	/// <summary>Weights and frequency table as JSON; null when there was nothing to train on.</summary>
	public string? ModelJson { get; set; }

	/// <summary>Test results and the conditions as JSON.</summary>
	public string EvaluationJson { get; set; } = string.Empty;

	/// <summary>Train/test assignment of every match ever split, as JSON; the next training starts from it.</summary>
	public string SplitJson { get; set; } = string.Empty;

	/// <summary>Uploaded pro demos that existed when the version was trained.</summary>
	public int DemoCount { get; set; }

	/// <summary>Different matches used.</summary>
	public int MatchCount { get; set; }

	/// <summary>Rounds used.</summary>
	public int RoundCount { get; set; }

	/// <summary>Our own matches among them.</summary>
	public int OwnMatchCount { get; set; }

	/// <summary>Whether every condition for switching it on was met.</summary>
	public bool Passed { get; set; }

	/// <summary>Whether this is the version in use.</summary>
	public bool IsActive { get; set; }

	#endregion
}
