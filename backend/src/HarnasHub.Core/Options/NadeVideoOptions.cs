namespace HarnasHub.Core.Options;

/// <summary>Limits of the team's own grenade videos.</summary>
public class NadeVideoOptions
{
	#region Public Fields

	/// <summary>Configuration section the options are bound from.</summary>
	public const string SectionName = "NadeVideos";

	#endregion

	#region Public Properties

	/// <summary>Space all grenade videos of the team may take, in megabytes.</summary>
	public int TeamLimitMb { get; set; } = 2048;

	#endregion
}
