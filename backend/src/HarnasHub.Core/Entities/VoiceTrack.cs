namespace HarnasHub.Core.Entities;

/// <summary>The voice of one person in one <see cref="VoiceRecording"/>.</summary>
public class VoiceTrack
{
	#region Public Properties

	public Guid Id { get; set; }
	public Guid RecordingId { get; set; }
	public Guid SpeakerId { get; set; }
	/// <summary>The staff's "only in this recording" choice.</summary>
	public Guid? UserId { get; set; }
	/// <summary>The same choice for somebody without an account.</summary>
	public string? Alias { get; set; }
	/// <summary>The finished file; null until the recording is put together.</summary>
	public string? ObjectKey { get; set; }
	public long SizeBytes { get; set; }
	public int DurationMs { get; set; }
	/// <summary>Pairs [startMs, endMs] of speech.</summary>
	public List<int> Speech { get; set; } = [];
	public int Packets { get; set; }
	public int LostPackets { get; set; }

	#endregion
}
