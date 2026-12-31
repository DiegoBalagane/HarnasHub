namespace HarnasHub.Core.Enums;

/// <summary>Why a voice recording ended.</summary>
public enum VoiceRecordingEndReason
{
	Manual = 0,
	ChannelEmpty = 1,
	TimeLimit = 2,
	Kicked = 3,
	Error = 4
}
