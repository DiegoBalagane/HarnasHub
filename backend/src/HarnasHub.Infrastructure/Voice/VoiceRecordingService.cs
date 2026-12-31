#region Usings

using System.Globalization;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Database;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Keeps the recording bot on Discord. Of several running instances only the holder of a database lock does so.
/// Without a token, the team's server or a file store it does nothing, and <see cref="Status"/> says why.</summary>
internal sealed class VoiceRecordingService : BackgroundService, IVoiceRecorder
{
	#region Private Fields

	// Differs from the keys of the other advisory locks.
	private const long LockKey = 0x48485F564F494345;
	private const int RejectedTokenCode = 4004;
	private const string Starting = "Bot się uruchamia. Spróbuj za chwilę.";
	private const string ConnectionLost = "Bot stracił połączenie z Discordem. Wróci za chwilę.";

	private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);
	private static readonly TimeSpan LockRetry = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan RecoverRetry = TimeSpan.FromSeconds(10);
	private static readonly TimeSpan ConnectRetry = TimeSpan.FromSeconds(30);

	// Below the 30 seconds the host waits for a service to stop.
	private static readonly TimeSpan SuspendLimit = TimeSpan.FromSeconds(25);

	private readonly VoiceRecordingSettings _settings;
	private readonly ulong _guildId;
	private readonly string? _disabledReason;
	private readonly string? _connectionString;
	private readonly IFileStorage _storage;
	private readonly IStorageOwnership _ownership;
	private readonly IRealtimeNotifier _notifier;
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly TimeProvider _time;
	private readonly ILogger<VoiceRecordingService> _logger;
	private volatile Stay? _stay;
	private volatile string? _problem = Starting;

	#endregion

	#region Constructors

	public VoiceRecordingService(
		IOptions<VoiceRecordingSettings> settings,
		IOptions<DiscordOAuthSettings> discord,
		IConfiguration configuration,
		IFileStorage storage,
		IStorageOwnership ownership,
		IRealtimeNotifier notifier,
		IServiceScopeFactory scopeFactory,
		TimeProvider time,
		ILogger<VoiceRecordingService> logger)
	{
		_settings = settings.Value;
		_connectionString = configuration.GetConnectionString("Database");
		_storage = storage;
		_ownership = ownership;
		_notifier = notifier;
		_scopeFactory = scopeFactory;
		_time = time;
		_logger = logger;

		var hasGuild = ulong.TryParse(discord.Value.RequiredGuildId, NumberStyles.None, CultureInfo.InvariantCulture, out _guildId);
		_disabledReason = string.IsNullOrWhiteSpace(_settings.BotToken) ? "Brak tokena bota (VoiceRecording__BotToken)."
			: !hasGuild ? "Brak identyfikatora serwera Discord drużyny (DiscordOAuth__RequiredGuildId)."
			: !storage.IsConfigured ? "Brak magazynu plików (S3__*)."
			: null;
	}

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public VoiceRecorderStatus Status
	{
		get
		{
			if (_stay is not { } stay)
			{
				return new VoiceRecorderStatus(_disabledReason is null, false, null, _disabledReason ?? _problem, []);
			}

			var isConnected = stay.Gateway.IsConnected;
			return new VoiceRecorderStatus(
				true,
				isConnected,
				stay.Controller.RecordingId,
				isConnected ? stay.Controller.Problem : ConnectionLost,
				stay.Gateway.Channels());
		}
	}

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<ErrorOr<Guid>> StartAsync(string channelId, Guid startedByUserId, CancellationToken cancellationToken) =>
		_stay is { } stay
			? stay.Controller.StartAsync(channelId, startedByUserId, cancellationToken)
			: Task.FromResult<ErrorOr<Guid>>(VoiceErrors.NotAvailable(Status.Problem ?? Starting));

	/// <inheritdoc />
	Task<ErrorOr<Success>> IVoiceRecorder.StopAsync(CancellationToken cancellationToken) =>
		_stay is { } stay
			? stay.Controller.StopAsync(cancellationToken)
			: Task.FromResult<ErrorOr<Success>>(VoiceErrors.NotAvailable(Status.Problem ?? Starting));

	#endregion

	#region Protected Methods

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		if (_disabledReason is not null)
		{
			_logger.LogInformation("Nagrywanie głosu wyłączone: {Reason}", _disabledReason);
			return;
		}

		if (!VoiceGateway.HasEncryptionLibrary())
		{
			_problem = "Na serwerze brakuje biblioteki libdave, bez której Discord nie wpuszcza bota na kanał.";
			_logger.LogError("Nagrywanie głosu wyłączone: {Reason}", _problem);
			return;
		}

		while (!stoppingToken.IsCancellationRequested)
		{
			var retry = LockRetry;
			try
			{
				await using var sessionLock = await SessionLock.TryAcquireAsync(_connectionString, LockKey, _logger, stoppingToken);
				if (sessionLock is not null)
				{
					retry = ConnectRetry;
					await StayAsync(sessionLock, stoppingToken);
				}
			}
			catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
			{
				_logger.LogError(ex, "Bot nagrywający przestał działać, spróbuje ponownie");
			}
			catch (Exception)
			{
				// The app is stopping, which interrupts whatever was going on.
				return;
			}

			await Task.Delay(retry, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
		}
	}

	#endregion

	#region Private Methods

	/// <summary>One stay on Discord, until the app stops, Discord ends it or the lock is lost.</summary>
	private async Task StayAsync(SessionLock sessionLock, CancellationToken stoppingToken)
	{
		await using var gateway = CreateGateway();
		if (gateway is null || !await ConnectAsync(gateway, stoppingToken))
		{
			return;
		}

		var controller = new RecordingController(
			gateway, new RecordingStore(_scopeFactory), new RecordingFinalizer(_storage, _ownership, _scopeFactory),
			_storage, _notifier, _settings, _time, _logger);
		using var finalizing = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
		var finalizer = controller.FinalizeLoopAsync(finalizing.Token);
		_stay = new Stay(gateway, controller);
		_logger.LogInformation("Bot nagrywający połączony z Discordem");
		try
		{
			await RunAsync(sessionLock, gateway, controller, stoppingToken);
			_problem = ConnectionLost;
		}
		finally
		{
			_stay = null;
			using var limit = new CancellationTokenSource(SuspendLimit);
			await controller.SuspendAsync(limit.Token);
			await finalizing.CancelAsync();
			await finalizer;
		}
	}

	private async Task RunAsync(SessionLock sessionLock, VoiceGateway gateway, RecordingController controller, CancellationToken stoppingToken)
	{
		var recoverAt = _time.GetTimestamp();
		var recoverDelay = TimeSpan.Zero;
		var lockCheckedAt = _time.GetTimestamp();
		var isRecovered = false;

		while (!gateway.IsClosed)
		{
			if (_time.GetElapsedTime(lockCheckedAt) >= LockRetry)
			{
				if (!await sessionLock.IsHeldAsync(stoppingToken))
				{
					return;
				}

				lockCheckedAt = _time.GetTimestamp();
			}

			try
			{
				if (!isRecovered && _time.GetElapsedTime(recoverAt) >= recoverDelay)
				{
					(recoverAt, recoverDelay) = (_time.GetTimestamp(), RecoverRetry);
					await controller.RecoverAsync(stoppingToken);
					isRecovered = true;
				}

				await controller.TickAsync(stoppingToken);
			}
			catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
			{
				_logger.LogError(ex, "Błąd nagrywania głosu, ponawiam");
			}

			await Task.Delay(TickInterval, stoppingToken);
		}
	}

	private VoiceGateway? CreateGateway()
	{
		try
		{
			return new VoiceGateway(_settings.BotToken.Trim(), _guildId, _logger);
		}
		catch (Exception ex)
		{
			// Only the type: the message could quote the token.
			_problem = "Token bota ma zły format.";
			_logger.LogError("Token bota nagrywającego ma zły format ({Error})", ex.GetType().Name);
			return null;
		}
	}

	private async Task<bool> ConnectAsync(VoiceGateway gateway, CancellationToken cancellationToken)
	{
		var commands = new VoiceCommands(this, gateway.Roster, _scopeFactory);
		try
		{
			await gateway.ConnectAsync(VoiceCommands.Definitions, commands.HandleAsync, cancellationToken);
			return true;
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			_problem = gateway.CloseCode == RejectedTokenCode ? "Discord odrzucił token bota."
				: ex is TimeoutException ? "Bot nie jest na serwerze Discord drużyny."
				: "Bot nie może połączyć się z Discordem.";
			_logger.LogError(ex, "Bot nagrywający: {Problem}", _problem);
			return false;
		}
	}

	private sealed record Stay(VoiceGateway Gateway, RecordingController Controller);

	#endregion
}
