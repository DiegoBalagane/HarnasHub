namespace HarnasHub.Core.Options;

/// <summary>Configuration of the Discord bot that records voice channels. Without a token the feature is off.</summary>
public class VoiceRecordingSettings
{
	#region Public Fields

	/// <summary>Configuration section the options are bound from.</summary>
	public const string SectionName = "VoiceRecording";

	#endregion

	#region Public Properties

	/// <summary>Token of the bot. A secret: never logged, never returned by the API.</summary>
	public string BotToken { get; set; } = string.Empty;

	/// <summary>Days a recording is kept after it ended.</summary>
	public int RetentionDays { get; set; } = 30;

	/// <summary>Space all recordings may take, in megabytes; above it no new one starts.</summary>
	public int TeamLimitMb { get; set; } = 5120;

	#endregion
}
