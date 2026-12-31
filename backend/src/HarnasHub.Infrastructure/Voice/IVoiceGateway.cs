#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Takes one packet of one person; the bytes are valid only during the call.</summary>
internal delegate void VoicePacketHandler(string discordId, ReadOnlySpan<byte> opus, uint ssrc, ushort sequence, uint timestamp);

/// <summary>What the recording logic needs from Discord, so that it can be tested without it.</summary>
internal interface IVoiceGateway
{
	#region Public Properties

	/// <summary>Discord id of the bot.</summary>
	string BotId { get; }

	/// <summary>Whether Discord's events are arriving.</summary>
	bool IsConnected { get; }

	/// <summary>Grows with every new session, after which Discord has forgotten where the bot was.</summary>
	int SessionNumber { get; }

	/// <summary>The voice server Discord last assigned to the bot.</summary>
	string? VoiceEndpoint { get; }

	/// <summary>Who sits where.</summary>
	VoiceRoster Roster { get; }

	#endregion

	#region Public Methods

	/// <summary>Name of a voice channel, or null when there is no such channel.</summary>
	string? ChannelName(string channelId);

	/// <summary>Joins a channel, muted but able to hear, and hands every packet to <paramref name="onPacket"/>.</summary>
	Task<ErrorOr<IVoiceSession>> JoinAsync(string channelId, VoicePacketHandler onPacket, CancellationToken cancellationToken);

	/// <summary>Takes the bot off its voice channel.</summary>
	Task LeaveAsync(CancellationToken cancellationToken);

	/// <summary>Posts on the channel's own chat; returns the message id, or null when Discord refused.</summary>
	Task<string?> PostAsync(string channelId, string text, CancellationToken cancellationToken);

	/// <summary>Replaces the text of the bot's message; a failure is only logged.</summary>
	Task EditAsync(string channelId, string messageId, string text, CancellationToken cancellationToken);

	#endregion
}

/// <summary>State of one voice connection.</summary>
internal enum VoiceSessionState
{
	Ready,
	Reconnecting,
	Closed
}

/// <summary>One connection to a voice channel. A lost connection is resumed by itself while Discord allows it; after that
/// the session is <see cref="VoiceSessionState.Closed"/> and a new one is needed.</summary>
internal interface IVoiceSession : IAsyncDisposable
{
	#region Public Properties

	/// <summary>Whether sound is coming in.</summary>
	VoiceSessionState State { get; }

	/// <summary>Discord's reason for closing the connection, if it gave one.</summary>
	int? CloseCode { get; }

	/// <summary>The voice server this session talks to.</summary>
	string Endpoint { get; }

	/// <summary>Packets handed over so far.</summary>
	int Received { get; }

	/// <summary>Packets that could not be decrypted or assigned to a person.</summary>
	int Unusable { get; }

	/// <summary>People Discord announced as speaking.</summary>
	IReadOnlyCollection<string> Speakers { get; }

	#endregion
}
