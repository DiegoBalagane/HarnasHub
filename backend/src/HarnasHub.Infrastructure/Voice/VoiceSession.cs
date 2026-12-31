#region Usings

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using NetCord.Gateway;
using NetCord.Gateway.Voice;
using NetCord.Logging;
using NetLogLevel = NetCord.Logging.LogLevel;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary><see cref="IVoiceSession"/> over a NetCord voice client.</summary>
internal sealed class VoiceSession : IVoiceSession
{
	#region Private Fields

	// A silent bot sends nothing by itself, and a router may drop such a connection.
	private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(15);

	private readonly VoiceClient _client;
	private readonly FrameLogger _frames;
	private readonly VoicePacketHandler _onPacket;
	private readonly ILogger _logger;
	private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly ConcurrentDictionary<string, bool> _speakers = new();
	private readonly CancellationTokenSource _stop = new();
	private Task _keepAlive = Task.CompletedTask;
	private int _received;
	private int _unknown;
	private volatile bool _isClosed;

	#endregion

	#region Constructors

	private VoiceSession(Func<VoiceClientConfiguration, VoiceClient> create, VoicePacketHandler onPacket, ILogger logger)
	{
		_onPacket = onPacket;
		_logger = logger;
		_frames = new FrameLogger(logger);
		_client = create(new VoiceClientConfiguration { Logger = _frames });
		_client.VoiceReceive += Receive;
		_client.Ready += () =>
		{
			_ready.TrySetResult();
			return default;
		};
		_client.Speaking += args =>
		{
			_speakers[args.UserId.ToString()] = true;
			return default;
		};
		_client.Disconnect += Disconnected;
	}

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public VoiceSessionState State => _isClosed || _client.Status == WebSocketStatus.Disconnected
		? VoiceSessionState.Closed
		: _client.Status == WebSocketStatus.Ready ? VoiceSessionState.Ready : VoiceSessionState.Reconnecting;

	/// <inheritdoc />
	public int? CloseCode { get; private set; }

	/// <inheritdoc />
	public string Endpoint => _client.Endpoint;

	/// <inheritdoc />
	public int Received => Volatile.Read(ref _received);

	/// <inheritdoc />
	public int Unusable => Volatile.Read(ref _unknown) + _frames.Undecrypted;

	/// <inheritdoc />
	public IReadOnlyCollection<string> Speakers => _speakers.Keys.ToList();

	#endregion

	#region Public Methods

	/// <summary>Connects; throws <see cref="TimeoutException"/> when the voice server does not let the bot in within
	/// <paramref name="limit"/>, and <see cref="NotSupportedException"/> when the bot is too old for it.</summary>
	public static async Task<VoiceSession> ConnectAsync(
		Func<VoiceClientConfiguration, VoiceClient> create, VoicePacketHandler onPacket, TimeSpan limit, ILogger logger,
		CancellationToken cancellationToken)
	{
		var session = new VoiceSession(create, onPacket, logger);
		try
		{
			using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			timeout.CancelAfter(limit);
			try
			{
				await session._client.StartAsync(timeout.Token);
				await session._ready.Task.WaitAsync(timeout.Token);
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
				throw new TimeoutException("Serwer głosowy Discorda nie odpowiedział w czasie.");
			}

			session._keepAlive = session.KeepAliveAsync(session._stop.Token);
			return session;
		}
		catch
		{
			await session.DisposeAsync();
			throw;
		}
	}

	/// <inheritdoc />
	public async ValueTask DisposeAsync()
	{
		if (_stop.IsCancellationRequested)
		{
			return;
		}

		_isClosed = true;
		await _stop.CancelAsync();
		await _keepAlive;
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
			_logger.LogDebug(ex, "Połączenie głosowe nie zamknęło się czysto");
			_client.Abort();
		}

		_client.Dispose();
	}

	#endregion

	#region Private Methods

	private ValueTask Receive(VoiceReceiveEventArgs args)
	{
		if (_client.Cache.SsrcUsers.TryGetValue(args.Ssrc, out var userId))
		{
			Interlocked.Increment(ref _received);
			_onPacket(userId.ToString(), args.Frame, args.Ssrc, args.SequenceNumber, args.Timestamp);
		}
		else
		{
			Interlocked.Increment(ref _unknown);
		}

		return default;
	}

	private ValueTask Disconnected(DisconnectEventArgs args)
	{
		CloseCode = (int?)args.CloseStatus;
		_logger.LogInformation("Utracono połączenie głosowe (kod {Code})", CloseCode);

		// NetCord would keep retrying with a protocol version that Discord has just refused.
		var isOutdated = RecordingRules.AfterClose(CloseCode, false, TimeSpan.Zero) == VoiceCloseDecision.Outdated;
		if (isOutdated || !args.Reconnect)
		{
			_isClosed = true;
			_ready.TrySetException(isOutdated
				? new NotSupportedException("Discord nie obsługuje tej wersji połączenia głosowego.")
				: new TimeoutException("Discord zamknął połączenie głosowe."));
		}

		return default;
	}

	private async Task KeepAliveAsync(CancellationToken cancellationToken)
	{
		using var timer = new PeriodicTimer(KeepAliveInterval);
		try
		{
			while (await timer.WaitForNextTickAsync(cancellationToken))
			{
				try
				{
					await _client.SendDatagramAsync(ReadOnlyMemory<byte>.Empty, cancellationToken);
				}
				catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
				{
					_logger.LogDebug(ex, "Nie wysłano pakietu podtrzymującego połączenie głosowe");
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
	}

	/// <summary>Counts the packets NetCord could not decrypt, which it reports only in its log, and passes real errors on.</summary>
	private sealed class FrameLogger(ILogger logger) : IVoiceLogger
	{
		private int _undecrypted;

		public int Undecrypted => Volatile.Read(ref _undecrypted);

		public bool IsEnabled(NetLogLevel logLevel) => logLevel >= NetLogLevel.Warning;

		public void Log<TState>(NetLogLevel logLevel, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			if (!IsEnabled(logLevel))
			{
				return;
			}

			var message = formatter(state, exception);
			if (message.StartsWith("Failed to decrypt", StringComparison.Ordinal))
			{
				Interlocked.Increment(ref _undecrypted);
			}
			else if (logLevel >= NetLogLevel.Error)
			{
				logger.LogWarning("Połączenie głosowe: {Message}", message);
			}
		}
	}

	#endregion
}
