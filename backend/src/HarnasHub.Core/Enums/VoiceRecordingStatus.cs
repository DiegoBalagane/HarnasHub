namespace HarnasHub.Core.Enums;

/// <summary>Where a voice recording is in its life.</summary>
public enum VoiceRecordingStatus
{
	/// <summary>The bot is on the channel, or was until the process stopped.</summary>
	Recording = 0,

	/// <summary>The talk is over and the tracks are being put together.</summary>
	Finalizing = 1,

	/// <summary>Every track can be played.</summary>
	Ready = 2,

	/// <summary>Storing failed; whatever was saved before that is kept.</summary>
	Failed = 3
}
