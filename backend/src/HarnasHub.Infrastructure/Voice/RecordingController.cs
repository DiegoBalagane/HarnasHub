#region Usings

using System.Collections.Concurrent;
using System.Globalization;
using System.Threading.Channels;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Life of a recording during one stay on Discord: starting, keeping the connection, storing every
/// <see cref="CutInterval"/>, ending, and picking up what a restart interrupted.</summary>
internal sealed class RecordingController(
	IVoiceGateway gateway,
	RecordingStore store,
	RecordingFinalizer finalizer,
	IFileStorage storage,
	IRealtimeNotifier notifier,
	VoiceRecordingSettings settings,
	TimeProvider time,
	ILogger logger)
{
	#region Public Fields

	/// <summary>How much sound a crash may cost.</summary>
	public static readonly TimeSpan CutInterval = TimeSpan.FromSeconds(30);

	#endregion

	#region Private Fields

	private const string Topic = "voice";
	private const int FinalizeAttempts = 4;
	private static readonly TimeSpan FinalizeRetry = TimeSpan.FromSeconds(30);
	private static readonly TimeSpan ReconnectLimit = TimeSpan.FromSeconds(30);
	private static readonly TimeSpan SuspendDrainLimit = TimeSpan.FromSeconds(12);
	private static readonly TimeSpan FinishDrainLimit = TimeSpan.FromMinutes(5);
	private static readonly TimeSpan FailedRetryPeriod = TimeSpan.FromDays(1);

	private readonly SemaphoreSlim _gate = new(1, 1);
	private readonly Channel<Guid> _toFinalize = Channel.CreateUnbounded<Guid>();
	private readonly ConcurrentDictionary<Guid, SegmentUploader> _finishing = new();
	private volatile ActiveRecording? _active;
	private volatile RecordingTracks? _sink;
	private volatile string? _problem;
	private bool _isRecovered;
	private bool _isSuspended;

	#endregion

	#region Public Properties

	/// <summary>Id of the running recording.</summary>
	public Guid? RecordingId => _active?.Id;

	/// <summary>What went wrong last; null once the bot joins a channel again.</summary>
	public string? Problem => _problem;

	#endregion

	#region Public Methods

	/// <summary>Joins the channel, announces the recording there and only then starts keeping sound.</summary>
	public async Task<ErrorOr<Guid>> StartAsync(string channelId, Guid startedByUserId, CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (_isSuspended || !_isRecovered)
			{
				return VoiceErrors.NotAvailable("Bot się uruchamia. Spróbuj za chwilę.");
			}

			if (_active is { } running)
			{
				return VoiceErrors.AlreadyRecording(running.ChannelName);
			}

			if (gateway.ChannelName(channelId) is not { } channelName)
			{
				return VoiceErrors.ChannelNotFound;
			}

			if (await store.UsedBytesAsync(cancellationToken) >= settings.TeamLimitMb * 1024L * 1024L)
			{
				return Refuse(VoiceErrors.StorageFull);
			}

			var joined = await JoinAsync(channelId, cancellationToken);
			return joined.IsError
				? joined.Errors
				: await BeginAsync(joined.Value, channelId, channelName, startedByUserId, cancellationToken);
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>Ends the running recording and leaves the channel.</summary>
	public async Task<ErrorOr<Success>> StopAsync(CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (_active is not { } active)
			{
				return VoiceErrors.NotRecording;
			}

			active.End ??= new RecordingEnd(VoiceRecordingEndReason.Manual, active.Clock.UtcNow);
			await FinishAsync(active, active.End, cancellationToken);

			return Result.Success;
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			// The end is remembered, so the next tick tries again.
			logger.LogError(ex, "Nie udało się zakończyć nagrania");
			return VoiceErrors.SaveFailed;
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>One step of the running recording; called about once a second.</summary>
	public async Task TickAsync(CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (_active is not { } active)
			{
				return;
			}

			active.End ??= EndByItself(active) ?? await KeepConnectedAsync(active, cancellationToken);
			if (active.End is { } end)
			{
				await FinishAsync(active, end, cancellationToken);
			}
			else if (active.Clock.Elapsed - active.LastCutAt >= CutInterval)
			{
				await CutAsync(active, cancellationToken);
			}
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>Picks up what the previous process left: goes on recording when that makes sense, otherwise puts together
	/// what was stored. No recording may start before this succeeded.</summary>
	public async Task RecoverAsync(CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (_isRecovered)
			{
				return;
			}

			var now = time.GetUtcNow().UtcDateTime;
			foreach (var recording in await store.UnfinishedAsync(now - FailedRetryPeriod, cancellationToken))
			{
				if (recording.Status == VoiceRecordingStatus.Recording)
				{
					var lastStored = recording.LastSegmentAtUtc ?? recording.StartedAtUtc;
					if (_active is null && RecordingRules.CanResume(lastStored, now, gateway.Roster.CountPeople(recording.ChannelId)))
					{
						_active = await RestoreAsync(recording, lastStored, cancellationToken);
						logger.LogInformation("Wznawiam nagranie {RecordingId} po restarcie", recording.Id);
						continue;
					}

					if (_active?.Id == recording.Id)
					{
						continue;
					}

					await store.EndAbandonedAsync(recording.Id, cancellationToken);
					await EditNoticeAsync(recording.ChannelId, recording.NoticeMessageId, lastStored - recording.StartedAtUtc, cancellationToken);
				}

				_toFinalize.Writer.TryWrite(recording.Id);
			}

			_isRecovered = true;
			await notifier.NotifyAsync(Topic, cancellationToken);
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>Leaves the channel without ending the recording, so that the next process goes on with it.</summary>
	public async Task SuspendAsync(CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			_isSuspended = true;
			if (_active is { } active)
			{
				await TryAsync("zakończyć nagrania przed wyłączeniem", () => active.End is { } end
					? FinishAsync(active, end, cancellationToken)
					: SuspendAsync(active, cancellationToken));
				_active = null;
				if (!_finishing.ContainsKey(active.Id))
				{
					await active.Uploader.DisposeAsync();
				}
			}

			foreach (var uploader in _finishing.Values)
			{
				await TryAsync("dosłać fragmentów nagrania", () => uploader.DrainAsync(SuspendDrainLimit, cancellationToken));
				await uploader.DisposeAsync();
			}
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>Puts finished recordings together, one at a time, until cancelled.</summary>
	public async Task FinalizeLoopAsync(CancellationToken cancellationToken)
	{
		try
		{
			await foreach (var recordingId in _toFinalize.Reader.ReadAllAsync(cancellationToken))
			{
				await FinalizeAsync(recordingId, cancellationToken);
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
	}

	#endregion

	#region Private Methods

	/// <summary>Keeps the reason for the admin panel.</summary>
	private Error Refuse(Error error)
	{
		_problem = error.Description;
		return error;
	}

	private async Task<ErrorOr<IVoiceSession>> JoinAsync(string channelId, CancellationToken cancellationToken)
	{
		var joined = await gateway.JoinAsync(channelId, Receive, cancellationToken);
		_problem = joined.IsError ? joined.FirstError.Description : null;

		return joined;
	}

	private void Receive(string discordId, ReadOnlySpan<byte> opus, uint ssrc, ushort sequence, uint timestamp)
	{
		if (!gateway.Roster.IsBot(discordId))
		{
			_sink?.Add(discordId, opus, ssrc, sequence, timestamp);
		}
	}

	private async Task<ErrorOr<Guid>> BeginAsync(
		IVoiceSession session, string channelId, string channelName, Guid startedByUserId, CancellationToken cancellationToken)
	{
		string? noticeId = null;
		try
		{
			var calendarEvent = await store.FindEventAsync(time.GetUtcNow().UtcDateTime, cancellationToken);
			noticeId = await gateway.PostAsync(
				channelId, RecordingNotice.Started(calendarEvent?.Opponent, settings.RetentionDays), cancellationToken);
			if (noticeId is null)
			{
				await AbandonAsync(session);
				return Refuse(VoiceErrors.NoticeRejected);
			}

			var recording = new VoiceRecording
			{
				Id = Guid.NewGuid(),
				ChannelId = channelId,
				ChannelName = channelName,
				EventId = calendarEvent?.Id,
				StartedByUserId = startedByUserId,
				Status = VoiceRecordingStatus.Recording,
				StartedAtUtc = time.GetUtcNow().UtcDateTime,
				NoticeMessageId = noticeId
			};
			// Not cancellable: an interrupted save could still leave a row that nobody ends.
			await store.AddAsync(recording, CancellationToken.None);

			var clock = new RecordingClock(time, recording.StartedAtUtc);
			var active = new ActiveRecording(
				recording, clock, new RecordingTracks(recording.Id, clock), new SegmentUploader(storage, logger));
			active.Connect(session, gateway.SessionNumber);
			_active = active;
			_sink = active.Tracks;
			logger.LogInformation("Nagranie {RecordingId} rozpoczęte", recording.Id);
			await notifier.NotifyAsync(Topic, cancellationToken);

			return recording.Id;
		}
		catch (Exception ex) when (_active is null)
		{
			logger.LogError(ex, "Nie udało się rozpocząć nagrania");
			await AbandonAsync(session);
			if (noticeId is not null)
			{
				await gateway.EditAsync(channelId, noticeId, "Nagrywanie się nie rozpoczęło.", CancellationToken.None);
			}

			return VoiceErrors.SaveFailed;
		}
	}

	private async Task AbandonAsync(IVoiceSession session)
	{
		await session.DisposeAsync();
		await TryAsync("opuścić kanału głosowego", () => gateway.LeaveAsync(CancellationToken.None));
	}

	private RecordingEnd? EndByItself(ActiveRecording active)
	{
		var now = active.Clock.Elapsed;
		if (active.Uploader.IsOverflowing)
		{
			_problem = "Magazyn plików nie odpowiadał, więc nagranie zostało przerwane.";
			return new RecordingEnd(VoiceRecordingEndReason.Error, active.Clock.UtcNow, StorageFailed: true);
		}

		// Without Discord's events the list of people is out of date and proves nothing.
		active.EmptySince = gateway.IsConnected && gateway.Roster.CountPeople(active.ChannelId) == 0 ? active.EmptySince ?? now : null;

		return RecordingRules.EndWithoutCommand(now, now - active.EmptySince) is { } reason
			? new RecordingEnd(reason, active.Clock.UtcNow)
			: null;
	}

	/// <summary>Watches the voice connection and returns to the channel after losing it. A result means the bot has to give up.</summary>
	private async Task<RecordingEnd?> KeepConnectedAsync(ActiveRecording active, CancellationToken cancellationToken)
	{
		if (active.Session is { } session)
		{
			switch (Judge(active, session))
			{
				case VoiceCloseDecision.Wait:
					return null;
				case VoiceCloseDecision.Leave:
					return new RecordingEnd(VoiceRecordingEndReason.Kicked, active.Clock.UtcNow);
				case VoiceCloseDecision.Outdated:
					_problem = VoiceErrors.BotOutdated.Description;
					return new RecordingEnd(VoiceRecordingEndReason.Error, active.Clock.UtcNow);
				default:
					await active.DisconnectAsync();
					active.NextJoinAt = active.Clock.Elapsed + RecordingRules.RejoinDelays[0];
					return null;
			}
		}

		if (active.RejoinAttempts >= RecordingRules.RejoinDelays.Count || active.AwayFor > RecordingRules.ResumeLimit)
		{
			return new RecordingEnd(VoiceRecordingEndReason.Error, active.Clock.UtcNow);
		}

		if (!gateway.IsConnected || active.Clock.Elapsed < active.NextJoinAt)
		{
			return null;
		}

		var joined = await JoinAsync(active.ChannelId, cancellationToken);
		if (joined.IsError)
		{
			active.RejoinAttempts++;
			active.NextJoinAt = active.Clock.Elapsed + RecordingRules.RejoinDelays.ElementAtOrDefault(active.RejoinAttempts);
			return joined.FirstError == VoiceErrors.BotOutdated
				? new RecordingEnd(VoiceRecordingEndReason.Error, active.Clock.UtcNow)
				: null;
		}

		active.Connect(joined.Value, gateway.SessionNumber);
		active.MarkBack();
		_sink = active.Tracks;

		return null;
	}

	private VoiceCloseDecision Judge(ActiveRecording active, IVoiceSession session)
	{
		var isServerChanged = gateway.VoiceEndpoint is { } endpoint && endpoint != session.Endpoint;
		if (gateway.IsConnected && gateway.Roster.ChannelOf(gateway.BotId) != active.ChannelId)
		{
			// A new gateway session forgets where the bot was; only within the same one it means somebody moved it.
			return gateway.SessionNumber == active.GatewaySession ? VoiceCloseDecision.Leave : VoiceCloseDecision.Rejoin;
		}

		if (session.State == VoiceSessionState.Closed)
		{
			active.MarkAway(active.Clock.Elapsed);
			return RecordingRules.AfterClose(session.CloseCode, isServerChanged, active.AwayFor ?? TimeSpan.Zero);
		}

		if (isServerChanged)
		{
			return VoiceCloseDecision.Rejoin;
		}

		if (session.State == VoiceSessionState.Ready)
		{
			active.MarkBack();
			return VoiceCloseDecision.Wait;
		}

		active.MarkAway(active.Clock.Elapsed);
		return active.AwayFor > ReconnectLimit ? VoiceCloseDecision.Rejoin : VoiceCloseDecision.Wait;
	}

	private async Task CutAsync(ActiveRecording active, CancellationToken cancellationToken)
	{
		active.LastCutAt = active.Clock.Elapsed;
		if (active.JudgeHearing())
		{
			if (active.RejoinedAsDeaf)
			{
				active.HasQualityIssues = true;
			}
			else
			{
				logger.LogWarning("Bot nie odszyfrowuje dźwięku, wchodzi na kanał ponownie");
				active.RejoinedAsDeaf = true;
				await active.DisconnectAsync();
				active.NextJoinAt = active.Clock.Elapsed;
			}
		}

		await RegisterTracksAsync(active, cancellationToken);
		active.Uploader.Enqueue(active.Clock.UtcNow, active.Tracks.Cut(active.Registered));
	}

	/// <summary>Saves the progress, after which the database knows every track heard so far.</summary>
	private async Task RegisterTracksAsync(ActiveRecording active, CancellationToken cancellationToken)
	{
		var totals = active.Tracks.Totals();
		await store.SaveProgressAsync(active, totals, gateway.Roster.NameOf, cancellationToken);
		active.Registered.UnionWith(totals.Select(total => total.Id));
	}

	/// <summary>Ends a recording. Every step may be repeated, because a failure leaves the rest to the next tick.</summary>
	private async Task FinishAsync(ActiveRecording active, RecordingEnd end, CancellationToken cancellationToken)
	{
		await LeaveChannelAsync(active);
		var heard = active.Tracks.Totals().Select(total => total.DiscordId);
		active.HasQualityIssues |= active.Speakers.Except(heard).Any(discordId => !gateway.Roster.IsBot(discordId));

		await RegisterTracksAsync(active, cancellationToken);
		await store.EndAsync(active, end, cancellationToken);

		if (!active.IsCutOff)
		{
			active.IsCutOff = true;
			if (!end.StorageFailed)
			{
				active.Uploader.Enqueue(end.AtUtc, active.Tracks.Finish(active.Registered, active.Clock.Elapsed - (active.Clock.UtcNow - end.AtUtc)));
			}
		}

		if (end.StorageFailed)
		{
			await active.Uploader.DisposeAsync();
		}
		else
		{
			_finishing[active.Id] = active.Uploader;
		}

		_active = null;
		_toFinalize.Writer.TryWrite(active.Id);
		logger.LogInformation("Nagranie {RecordingId} zakończone: {Reason}", active.Id, end.Reason);

		await EditNoticeAsync(active.ChannelId, active.NoticeMessageId, active.Clock.Elapsed, cancellationToken);
		await notifier.NotifyAsync(Topic, cancellationToken);
	}

	private async Task SuspendAsync(ActiveRecording active, CancellationToken cancellationToken)
	{
		await LeaveChannelAsync(active);
		await RegisterTracksAsync(active, cancellationToken);
		active.Uploader.Enqueue(active.Clock.UtcNow, active.Tracks.Suspend(active.Registered));
		await active.Uploader.DrainAsync(SuspendDrainLimit, cancellationToken);
		await RegisterTracksAsync(active, cancellationToken);
	}

	private async Task LeaveChannelAsync(ActiveRecording active)
	{
		_sink = null;
		active.Tracks.Close();
		active.MarkBack();
		await TryAsync("zamknąć połączenia głosowego", active.DisconnectAsync);
		await TryAsync("opuścić kanału głosowego", async () =>
		{
			using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
			await gateway.LeaveAsync(limit.Token);
		});
	}

	/// <summary>Rebuilds a recording from its stored segments. The bot is not on the channel yet; the next tick joins.</summary>
	private async Task<ActiveRecording> RestoreAsync(VoiceRecording recording, DateTime lastStoredUtc, CancellationToken cancellationToken)
	{
		var clock = new RecordingClock(time, recording.StartedAtUtc);
		var tracks = new RecordingTracks(recording.Id, clock);
		var registered = await store.TracksAsync(recording.Id, cancellationToken);
		var stored = RecordingClock.ToSamples(lastStoredUtc - recording.StartedAtUtc);

		foreach (var track in registered)
		{
			var keys = await storage.ListKeysAsync(StorageKeys.VoiceSegmentPrefix(recording.Id, track.Id), cancellationToken);
			if (keys.Max(StringComparer.Ordinal) is not { } lastKey)
			{
				tracks.Restore(track);
				continue;
			}

			await using var content = await storage.OpenReadAsync(lastKey, cancellationToken);
			using var segment = new MemoryStream();
			await content.CopyToAsync(segment, cancellationToken);
			var lastPage = OggPage.LastOf(segment.ToArray());
			tracks.Restore(track, lastPage, int.Parse(Path.GetFileNameWithoutExtension(lastKey), CultureInfo.InvariantCulture) + 1);
			stored = Math.Max(stored, lastPage.Granule);
		}

		var active = new ActiveRecording(recording, clock, tracks, new SegmentUploader(storage, logger));
		active.Registered.UnionWith(registered.Select(track => track.Id));
		active.MarkAway(TimeSpan.FromMilliseconds(OggOpusScan.ToMs(stored)));

		return active;
	}

	private async Task FinalizeAsync(Guid recordingId, CancellationToken cancellationToken)
	{
		for (var attempt = 1; ; attempt++)
		{
			try
			{
				if (_finishing.TryGetValue(recordingId, out var uploader))
				{
					if (!await uploader.DrainAsync(FinishDrainLimit, cancellationToken))
					{
						await store.FailAsync(recordingId, cancellationToken);
					}

					_finishing.TryRemove(recordingId, out _);
					await uploader.DisposeAsync();
				}

				await finalizer.FinalizeAsync(recordingId, cancellationToken);
				await notifier.NotifyAsync(Topic, cancellationToken);
				return;
			}
			catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
			{
				logger.LogError(ex, "Nie udało się złożyć nagrania {RecordingId} (próba {Attempt})", recordingId, attempt);
			}

			if (attempt == FinalizeAttempts)
			{
				await TryAsync("oznaczyć nagrania jako nieudane", () => store.FailAsync(recordingId, cancellationToken));
				await notifier.NotifyAsync(Topic, cancellationToken);
				return;
			}

			await Task.Delay(FinalizeRetry * attempt * attempt, cancellationToken);
		}
	}

	private Task EditNoticeAsync(string channelId, string? messageId, TimeSpan length, CancellationToken cancellationToken) =>
		messageId is null ? Task.CompletedTask : gateway.EditAsync(channelId, messageId, RecordingNotice.Ended(length), cancellationToken);

	private async Task TryAsync(string what, Func<Task> action)
	{
		try
		{
			await action();
		}
		catch (Exception ex)
		{
			logger.LogWarning(ex, "Nie udało się {What}", what);
		}
	}

	#endregion
}
