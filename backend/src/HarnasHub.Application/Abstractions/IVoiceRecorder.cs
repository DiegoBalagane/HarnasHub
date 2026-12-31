using ErrorOr;

namespace HarnasHub.Application.Abstractions;

/// <summary>The recording bot as seen by the rest of the app.</summary>
public interface IVoiceRecorder
{
	#region Public Properties

	/// <summary>What the bot is doing right now.</summary>
	VoiceRecorderStatus Status { get; }

	#endregion

	#region Public Methods

	/// <summary>Joins the channel and records it; returns the id of the new recording.</summary>
	Task<ErrorOr<Guid>> StartAsync(string channelId, Guid startedByUserId, CancellationToken cancellationToken);

	/// <summary>Ends the running recording; its tracks are put together afterwards, in the background.</summary>
	Task<ErrorOr<Success>> StopAsync(CancellationToken cancellationToken);

	#endregion
}

/// <summary>State of the recording bot. <paramref name="Problem"/> says in plain words why it cannot record.</summary>
public record VoiceRecorderStatus(
	bool IsConfigured, bool IsConnected, Guid? RecordingId, string? Problem, IReadOnlyList<VoiceChannelInfo> Channels);

/// <summary>A voice channel of the team's server; bots do not count as members.</summary>
public record VoiceChannelInfo(string Id, string Name, int MembersOnChannel);
