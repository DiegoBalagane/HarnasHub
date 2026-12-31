#region Usings

using System.Runtime.InteropServices;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Gateway.Voice;
using NetCord.Rest;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary><see cref="IVoiceGateway"/> over one NetCord gateway client, limited to the team's server.</summary>
internal sealed class VoiceGateway : IVoiceGateway, IAsyncDisposable
{
	#region Private Fields

	// Discord does not answer at all when the bot may not enter, so waiting longer brings nothing.
	private static readonly TimeSpan JoinLimit = TimeSpan.FromSeconds(8);
	private static readonly TimeSpan VoiceReadyLimit = TimeSpan.FromSeconds(20);
	private static readonly TimeSpan ConnectLimit = TimeSpan.FromSeconds(30);

	private readonly GatewayClient _client;
	private readonly ulong _guildId;
	private readonly ILogger _logger;
	private readonly TaskCompletionSource _guildSeen = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private Func<string, string, CancellationToken, Task<string>>? _onCommand;
	private int _sessionNumber;
	private volatile string? _voiceEndpoint;
	private volatile bool _isClosed;

	#endregion

	#region Constructors

	/// <summary>Prepares the client; nothing is sent before <see cref="ConnectAsync"/>.</summary>
	public VoiceGateway(string token, ulong guildId, ILogger logger)
	{
		_guildId = guildId;
		_logger = logger;
		// No logger for NetCord itself: its messages may quote what is sent, and the token must never reach a log.
		_client = new GatewayClient(new BotToken(token), new GatewayClientConfiguration
		{
			Intents = GatewayIntents.Guilds | GatewayIntents.GuildVoiceStates
		});
		_client.Ready += _ =>
		{
			Interlocked.Increment(ref _sessionNumber);
			return default;
		};
		_client.GuildCreate += GuildArrived;
		_client.VoiceStateUpdate += PersonMoved;
		_client.VoiceServerUpdate += args =>
		{
			if (args.GuildId == _guildId && args.Endpoint is not null)
			{
				_voiceEndpoint = args.Endpoint;
			}

			return default;
		};
		_client.InteractionCreate += CommandArrived;
		_client.Disconnect += Disconnected;
	}

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public string BotId => _client.Id.ToString();

	/// <inheritdoc />
	public bool IsConnected => !_isClosed && _client.Status == WebSocketStatus.Ready;

	/// <summary>Whether Discord ended the session for good, so a new client is needed.</summary>
	public bool IsClosed => _isClosed || _client.Status == WebSocketStatus.Disconnected;

	/// <summary>Discord's reason for ending the session, if it gave one.</summary>
	public int? CloseCode { get; private set; }

	/// <inheritdoc />
	public int SessionNumber => Volatile.Read(ref _sessionNumber);

	/// <inheritdoc />
	public string? VoiceEndpoint => _voiceEndpoint;

	/// <inheritdoc />
	public VoiceRoster Roster { get; } = new();

	#endregion

	#region Public Methods

	/// <summary>Signs in, waits for the team's server and registers the commands. <paramref name="onCommand"/> gets the
	/// command and who typed it, and returns the answer.</summary>
	public async Task ConnectAsync(
		IEnumerable<SlashCommandProperties> commands, Func<string, string, CancellationToken, Task<string>> onCommand,
		CancellationToken cancellationToken)
	{
		_onCommand = onCommand;
		await _client.StartAsync(cancellationToken: cancellationToken);
		await _guildSeen.Task.WaitAsync(ConnectLimit, cancellationToken);
		await _client.Rest.BulkOverwriteGuildApplicationCommandsAsync(
			_client.Id, _guildId, commands, cancellationToken: cancellationToken);
	}

	/// <summary>Voice channels of the team's server in Discord's order, with the people on them.</summary>
	public IReadOnlyList<VoiceChannelInfo> Channels() =>
		VoiceChannels()
			.OrderBy(channel => channel.Position)
			.Select(channel => new VoiceChannelInfo(channel.Id.ToString(), channel.Name, Roster.CountPeople(channel.Id.ToString())))
			.ToList();

	/// <inheritdoc />
	public string? ChannelName(string channelId) =>
		VoiceChannels().FirstOrDefault(channel => channel.Id.ToString() == channelId)?.Name;

	/// <inheritdoc />
	public async Task<ErrorOr<IVoiceSession>> JoinAsync(string channelId, VoicePacketHandler onPacket, CancellationToken cancellationToken)
	{
		var channel = ulong.Parse(channelId);
		try
		{
			// A place left over from before a restart would keep Discord from assigning a voice server.
			await LeaveAsync(cancellationToken);
			var (state, server) = await EnterAsync(channel, cancellationToken);

			return await VoiceSession.ConnectAsync(
				configuration => new VoiceClient(_client.Id, state.SessionId, server.Endpoint!, _guildId, channel, server.Token, configuration),
				onPacket, VoiceReadyLimit, _logger, cancellationToken);
		}
		catch (JoinRefusedException)
		{
			await TryLeaveAsync();
			return VoiceErrors.NoChannelAccess;
		}
		catch (NotSupportedException)
		{
			await TryLeaveAsync();
			return VoiceErrors.BotOutdated;
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			_logger.LogWarning(ex, "Bot nie połączył się z kanałem głosowym");
			await TryLeaveAsync();
			return VoiceErrors.NoVoiceConnection;
		}
	}

	/// <inheritdoc />
	public async Task LeaveAsync(CancellationToken cancellationToken)
	{
		if (Roster.ChannelOf(BotId) is null)
		{
			return;
		}

		await _client.UpdateVoiceStateAsync(new VoiceStateProperties(_guildId, null), cancellationToken: cancellationToken);
		for (var waited = 0; waited < 20 && Roster.ChannelOf(BotId) is not null; waited++)
		{
			await Task.Delay(100, cancellationToken);
		}
	}

	/// <inheritdoc />
	public async Task<string?> PostAsync(string channelId, string text, CancellationToken cancellationToken)
	{
		try
		{
			var message = await _client.Rest.SendMessageAsync(
				ulong.Parse(channelId), new MessageProperties { Content = text, AllowedMentions = AllowedMentionsProperties.None },
				cancellationToken: cancellationToken);

			return message.Id.ToString();
		}
		catch (RestException ex)
		{
			_logger.LogWarning("Discord nie przyjął komunikatu o nagrywaniu ({Status})", ex.StatusCode);
			return null;
		}
	}

	/// <inheritdoc />
	public async Task EditAsync(string channelId, string messageId, string text, CancellationToken cancellationToken)
	{
		try
		{
			await _client.Rest.ModifyMessageAsync(
				ulong.Parse(channelId), ulong.Parse(messageId), message => message.Content = text, cancellationToken: cancellationToken);
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			_logger.LogWarning(ex, "Nie udało się zmienić komunikatu o nagrywaniu");
		}
	}

	/// <summary>Signs out.</summary>
	public async ValueTask DisposeAsync()
	{
		_isClosed = true;
		try
		{
			if (_client.Status != WebSocketStatus.Disconnected)
			{
				using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
				await _client.CloseAsync(cancellationToken: limit.Token);
			}
		}
		catch (Exception ex)
		{
			_logger.LogDebug(ex, "Połączenie z Discordem nie zamknęło się czysto");
			_client.Abort();
		}

		_client.Dispose();
	}

	/// <summary>Whether the native library Discord's voice encryption needs is on this machine.</summary>
	public static bool HasEncryptionLibrary()
	{
		if (!NativeLibrary.TryLoad("libdave", typeof(GatewayClient).Assembly, null, out var library))
		{
			return false;
		}

		NativeLibrary.Free(library);
		return true;
	}

	#endregion

	#region Private Methods

	private IEnumerable<IVoiceGuildChannel> VoiceChannels() =>
		_client.Cache.Guilds.TryGetValue(_guildId, out var guild) ? guild.Channels.Values.OfType<VoiceGuildChannel>() : [];

	/// <summary>Asks for a place on the channel and waits for the two events that describe the voice server.</summary>
	private async Task<(VoiceState State, VoiceServerUpdateEventArgs Server)> EnterAsync(ulong channelId, CancellationToken cancellationToken)
	{
		var state = new TaskCompletionSource<VoiceState>(TaskCreationOptions.RunContinuationsAsynchronously);
		var server = new TaskCompletionSource<VoiceServerUpdateEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
		_client.VoiceStateUpdate += OnState;
		_client.VoiceServerUpdate += OnServer;
		try
		{
			await _client.UpdateVoiceStateAsync(
				new VoiceStateProperties(_guildId, channelId) { SelfMute = true, SelfDeaf = false }, cancellationToken: cancellationToken);
			var entered = await state.Task.WaitAsync(JoinLimit, cancellationToken);

			return (entered, await server.Task.WaitAsync(JoinLimit, cancellationToken));
		}
		catch (TimeoutException) when (!state.Task.IsCompleted)
		{
			throw new JoinRefusedException();
		}
		finally
		{
			_client.VoiceStateUpdate -= OnState;
			_client.VoiceServerUpdate -= OnServer;
		}

		ValueTask OnState(VoiceState update)
		{
			if (update.UserId == _client.Id && update.ChannelId == channelId)
			{
				state.TrySetResult(update);
			}

			return default;
		}

		ValueTask OnServer(VoiceServerUpdateEventArgs update)
		{
			if (update.GuildId == _guildId && update.Endpoint is not null)
			{
				server.TrySetResult(update);
			}

			return default;
		}
	}

	private async Task TryLeaveAsync()
	{
		try
		{
			using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
			await LeaveAsync(limit.Token);
		}
		catch (Exception ex)
		{
			_logger.LogDebug(ex, "Bot nie opuścił kanału głosowego");
		}
	}

	private ValueTask GuildArrived(GuildCreateEventArgs args)
	{
		if (args.GuildId != _guildId || args.Guild is not { } guild)
		{
			return default;
		}

		Roster.Clear();
		foreach (var user in guild.Users.Values)
		{
			Meet(user);
		}

		foreach (var state in guild.VoiceStates.Values)
		{
			Roster.Move(state.UserId.ToString(), state.ChannelId?.ToString());
		}

		_guildSeen.TrySetResult();
		return default;
	}

	private ValueTask PersonMoved(VoiceState state)
	{
		if (state.GuildId == _guildId)
		{
			if (state.User is { } user)
			{
				Meet(user);
			}

			Roster.Move(state.UserId.ToString(), state.ChannelId?.ToString());
		}

		return default;
	}

	private void Meet(GuildUser user) =>
		Roster.Meet(user.Id.ToString(), user.Nickname ?? user.GlobalName ?? user.Username, user.IsBot);

	private ValueTask Disconnected(DisconnectEventArgs args)
	{
		if (!args.Reconnect)
		{
			CloseCode = (int?)args.CloseStatus;
			_isClosed = true;
			_guildSeen.TrySetException(new InvalidOperationException("Discord zamknął połączenie bota."));
		}

		return default;
	}

	private ValueTask CommandArrived(Interaction interaction)
	{
		if (interaction is SlashCommandInteraction command && command.GuildId == _guildId && _onCommand is { } onCommand)
		{
			// Not awaited: joining a channel needs further events, which must keep flowing.
			_ = AnswerAsync(command, onCommand);
		}

		return default;
	}

	private async Task AnswerAsync(SlashCommandInteraction command, Func<string, string, CancellationToken, Task<string>> onCommand)
	{
		try
		{
			// Discord waits three seconds for the first reaction, joining may take longer.
			await command.SendResponseAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));
			var answer = await onCommand(command.Data.Name, command.User.Id.ToString(), CancellationToken.None);
			await command.ModifyResponseAsync(message =>
			{
				message.Content = answer;
				message.AllowedMentions = AllowedMentionsProperties.None;
			});
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Nie udało się odpowiedzieć na komendę {Command}", command.Data.Name);
		}
	}

	private sealed class JoinRefusedException : Exception;

	#endregion
}
