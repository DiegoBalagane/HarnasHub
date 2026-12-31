using HarnasHub.Core.Enums;

namespace HarnasHub.Core.Entities;

/// <summary>One recorded talk on a Discord voice channel.</summary>
public class VoiceRecording
{
	#region Public Properties

	public Guid Id { get; set; }
	public string ChannelId { get; set; } = string.Empty;
	public string ChannelName { get; set; } = string.Empty;
	/// <summary>The calendar event nearest to the start; a loose link without a foreign key.</summary>
	public Guid? EventId { get; set; }
	/// <summary>Matches pinned to the recording by hand.</summary>
	public List<Guid> LinkedMatchIds { get; set; } = [];
	public Guid StartedByUserId { get; set; }
	public VoiceRecordingStatus Status { get; set; }
	public VoiceRecordingEndReason? EndReason { get; set; }
	/// <summary>Second 0 of every track.</summary>
	public DateTime StartedAtUtc { get; set; }
	public DateTime? EndedAtUtc { get; set; }
	/// <summary>Until when everything heard is safely stored; renewed also while nobody speaks.</summary>
	public DateTime? LastSegmentAtUtc { get; set; }
	/// <summary>Pairs [startMs, endMs] during which the bot was away.</summary>
	public List<int> Gaps { get; set; } = [];
	public bool HasQualityIssues { get; set; }
	public bool KeepForever { get; set; }
	public string? NoticeMessageId { get; set; }

	#endregion
}
