#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Everything the bot keeps in memory about the recording it is making.</summary>
internal sealed class ActiveRecording(VoiceRecording recording, RecordingClock clock, RecordingTracks tracks, SegmentUploader uploader)
{
	#region Private Fields

	private readonly HashSet<string> _speakers = [];
	private TimeSpan? _awaySince;
	private int _judgedReceived;
	private int _judgedUnusable;

	#endregion

	#region Public Properties

	public Guid Id { get; } = recording.Id;

	public string ChannelId { get; } = recording.ChannelId;

	public string ChannelName { get; } = recording.ChannelName;

	public string? NoticeMessageId { get; } = recording.NoticeMessageId;

	public RecordingClock Clock { get; } = clock;

	public RecordingTracks Tracks { get; } = tracks;

	public SegmentUploader Uploader { get; } = uploader;

	/// <summary>Tracks the database already knows.</summary>
	public HashSet<Guid> Registered { get; } = [];

	/// <summary>Pairs [startMs, endMs] while the bot was away.</summary>
	public List<int> Gaps { get; } = [.. recording.Gaps];

	public bool HasQualityIssues { get; set; } = recording.HasQualityIssues;

	/// <summary>The voice connection; null while the bot is trying to return.</summary>
	public IVoiceSession? Session { get; private set; }

	/// <summary>Number of the gateway session the bot joined in.</summary>
	public int GatewaySession { get; private set; }

	/// <summary>Attempts to return made since the connection was lost.</summary>
	public int RejoinAttempts { get; set; }

	/// <summary>When the next attempt may start.</summary>
	public TimeSpan NextJoinAt { get; set; }

	/// <summary>Since when nobody has been on the channel.</summary>
	public TimeSpan? EmptySince { get; set; }

	/// <summary>When the last segments were cut.</summary>
	public TimeSpan LastCutAt { get; set; } = clock.Elapsed;

	/// <summary>Whether the bot already returned once because it could not decrypt what it heard.</summary>
	public bool RejoinedAsDeaf { get; set; }

	/// <summary>Set once the recording is to end; ending may take several attempts.</summary>
	public RecordingEnd? End { get; set; }

	/// <summary>Whether the last segments were handed to the uploader.</summary>
	public bool IsCutOff { get; set; }

	/// <summary>How long the bot has been away, or null while it hears the channel.</summary>
	public TimeSpan? AwayFor => Clock.Elapsed - _awaySince;

	/// <summary>People announced as speaking.</summary>
	public IReadOnlyCollection<string> Speakers => _speakers;

	#endregion

	#region Public Methods

	/// <summary>Uses a new voice connection.</summary>
	public void Connect(IVoiceSession session, int gatewaySession)
	{
		Session = session;
		GatewaySession = gatewaySession;
		RejoinAttempts = 0;
		_judgedReceived = _judgedUnusable = 0;
	}

	/// <summary>Drops the voice connection, keeping what it knew about the speakers.</summary>
	public async Task DisconnectAsync()
	{
		if (Session is not { } session)
		{
			return;
		}

		MarkAway(Clock.Elapsed);
		_speakers.UnionWith(session.Speakers);
		Session = null;
		await session.DisposeAsync();
	}

	/// <summary>Opens a gap at <paramref name="since"/>, unless one is open.</summary>
	public void MarkAway(TimeSpan since) => _awaySince ??= since;

	/// <summary>Closes the open gap, if any.</summary>
	public void MarkBack()
	{
		if (_awaySince is { } since)
		{
			Gaps.Add((int)since.TotalMilliseconds);
			Gaps.Add((int)Clock.Elapsed.TotalMilliseconds);
			_awaySince = null;
		}
	}

	/// <summary>Whether too much could not be decrypted since the last call.</summary>
	public bool JudgeHearing()
	{
		if (Session is not { } session)
		{
			return false;
		}

		var (received, unusable) = (session.Received, session.Unusable);
		var isDeaf = RecordingRules.IsDeaf(received - _judgedReceived, unusable - _judgedUnusable);
		(_judgedReceived, _judgedUnusable) = (received, unusable);

		return isDeaf;
	}

	#endregion
}

/// <summary>How a recording ends. <paramref name="StorageFailed"/> means part of it could not be stored.</summary>
internal sealed record RecordingEnd(VoiceRecordingEndReason Reason, DateTime AtUtc, bool StorageFailed = false);
