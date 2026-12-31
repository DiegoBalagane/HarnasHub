using ErrorOr;
using HarnasHub.Infrastructure.Voice;

namespace HarnasHub.Tests.Infrastructure.Voice;

/// <summary>Discord as the recording logic sees it, driven by the test.</summary>
internal sealed class FakeVoiceGateway : IVoiceGateway
{
	#region Private Fields

	private readonly Dictionary<string, ushort> _sequences = [];
	private VoicePacketHandler? _onPacket;

	#endregion

	#region Constructors

	public FakeVoiceGateway() => Roster.Meet(BotId, "HarnasHub", isBot: true);

	#endregion

	#region Public Properties

	public string BotId => "999";

	public bool IsConnected { get; set; } = true;

	public int SessionNumber { get; set; } = 1;

	public string? VoiceEndpoint { get; set; } = "voice-1";

	public VoiceRoster Roster { get; } = new();

	/// <summary>What the bot did, in order.</summary>
	public List<string> Log { get; } = [];

	/// <summary>The current voice connection.</summary>
	public FakeVoiceSession? Session { get; private set; }

	/// <summary>When set, joining fails with it.</summary>
	public Error? JoinError { get; set; }

	/// <summary>Whether Discord lets the bot write on the channel.</summary>
	public bool AcceptsMessages { get; set; } = true;

	/// <summary>Runs just before the notice is posted.</summary>
	public Action? BeforePost { get; set; }

	#endregion

	#region Public Methods

	public string? ChannelName(string channelId) => channelId == "10" ? "Mecz" : null;

	public Task<ErrorOr<IVoiceSession>> JoinAsync(string channelId, VoicePacketHandler onPacket, CancellationToken cancellationToken)
	{
		Log.Add("join");
		if (JoinError is { } error)
		{
			return Task.FromResult<ErrorOr<IVoiceSession>>(error);
		}

		_onPacket = onPacket;
		Roster.Move(BotId, channelId);
		Session = new FakeVoiceSession(VoiceEndpoint!);
		return Task.FromResult(ErrorOrFactory.From<IVoiceSession>(Session));
	}

	public Task LeaveAsync(CancellationToken cancellationToken)
	{
		Log.Add("leave");
		Roster.Move(BotId, null);
		return Task.CompletedTask;
	}

	public Task<string?> PostAsync(string channelId, string text, CancellationToken cancellationToken)
	{
		BeforePost?.Invoke();
		Log.Add("post");
		return Task.FromResult(AcceptsMessages ? "555" : null);
	}

	public Task EditAsync(string channelId, string messageId, string text, CancellationToken cancellationToken)
	{
		Log.Add("edit");
		return Task.CompletedTask;
	}

	/// <summary>Puts a person on the recorded channel.</summary>
	public void Enter(string discordId, bool isBot = false)
	{
		Roster.Meet(discordId, $"Osoba {discordId}", isBot);
		Roster.Move(discordId, "10");
	}

	/// <summary>Delivers one packet of speech.</summary>
	public void Say(string discordId, uint ssrc = 1)
	{
		var sequence = _sequences[discordId] = (ushort)(_sequences.GetValueOrDefault(discordId) + 1);
		_onPacket!(discordId, OggReader.Speech(), ssrc, sequence, 0);
	}

	#endregion
}

/// <summary>A voice connection the test can break.</summary>
internal sealed class FakeVoiceSession(string endpoint) : IVoiceSession
{
	#region Public Properties

	public VoiceSessionState State { get; set; } = VoiceSessionState.Ready;

	public int? CloseCode { get; private set; }

	public string Endpoint { get; } = endpoint;

	public int Received { get; set; }

	public int Unusable { get; set; }

	public IReadOnlyCollection<string> Speakers { get; set; } = [];

	#endregion

	#region Public Methods

	/// <summary>Ends the connection as Discord would.</summary>
	public void Close(int code)
	{
		CloseCode = code;
		State = VoiceSessionState.Closed;
	}

	public ValueTask DisposeAsync() => ValueTask.CompletedTask;

	#endregion
}
