#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Stores the segments of one recording in the background, strictly in order, so what is stored is always an
/// unbroken beginning of each track. While the store does not answer, segments wait in memory up to a limit.</summary>
internal sealed class SegmentUploader : IAsyncDisposable
{
	#region Public Fields

	/// <summary>How much may wait before the recording has to give up.</summary>
	public const long MaxWaitingBytes = 20 * 1024 * 1024;

	#endregion

	#region Private Fields

	private static readonly TimeSpan UploadTimeout = TimeSpan.FromSeconds(30);
	private readonly IFileStorage _storage;
	private readonly ILogger _logger;
	private readonly TimeSpan _retryDelay;
	private readonly Lock _lock = new();
	private readonly Queue<Batch> _waiting = [];
	private readonly SemaphoreSlim _signal = new(0);
	private readonly CancellationTokenSource _stop = new();
	private readonly Task _pump;
	private long _waitingBytes;
	private DateTime? _storedUntilUtc;

	#endregion

	#region Constructors

	/// <summary>Starts the background upload.</summary>
	public SegmentUploader(IFileStorage storage, ILogger logger, TimeSpan? retryDelay = null)
	{
		_storage = storage;
		_logger = logger;
		_retryDelay = retryDelay ?? TimeSpan.FromSeconds(5);
		_pump = PumpAsync(_stop.Token);
	}

	#endregion

	#region Public Properties

	/// <summary>Whether more waits than memory may hold.</summary>
	public bool IsOverflowing
	{
		get
		{
			lock (_lock)
			{
				return _waitingBytes > MaxWaitingBytes;
			}
		}
	}

	/// <summary>Moment of the last cut stored in full; null before the first one.</summary>
	public DateTime? StoredUntilUtc
	{
		get
		{
			lock (_lock)
			{
				return _storedUntilUtc;
			}
		}
	}

	#endregion

	#region Public Methods

	/// <summary>Queues everything cut at <paramref name="cutAtUtc"/>, which may be nothing.</summary>
	public void Enqueue(DateTime cutAtUtc, IReadOnlyList<VoiceSegment> segments)
	{
		lock (_lock)
		{
			_waiting.Enqueue(new Batch(cutAtUtc, segments));
			_waitingBytes += segments.Sum(segment => (long)segment.Content.Length);
		}

		_signal.Release();
	}

	/// <summary>Waits until everything queued is stored; false when that takes longer than <paramref name="limit"/>.</summary>
	public async Task<bool> DrainAsync(TimeSpan limit, CancellationToken cancellationToken)
	{
		var end = Environment.TickCount64 + (long)limit.TotalMilliseconds;
		while (true)
		{
			lock (_lock)
			{
				if (_waiting.Count == 0)
				{
					return true;
				}
			}

			if (Environment.TickCount64 >= end)
			{
				return false;
			}

			await Task.Delay(50, cancellationToken);
		}
	}

	/// <summary>Stops the upload; whatever still waits is lost.</summary>
	public async ValueTask DisposeAsync()
	{
		if (_stop.IsCancellationRequested)
		{
			return;
		}

		await _stop.CancelAsync();
		await _pump;
	}

	#endregion

	#region Private Methods

	private async Task PumpAsync(CancellationToken cancellationToken)
	{
		try
		{
			while (true)
			{
				await _signal.WaitAsync(cancellationToken);
				Batch batch;
				lock (_lock)
				{
					batch = _waiting.Peek();
				}

				foreach (var segment in batch.Segments)
				{
					await StoreAsync(segment, cancellationToken);
				}

				lock (_lock)
				{
					_waiting.Dequeue();
					_storedUntilUtc = batch.CutAtUtc;
				}
			}
		}
		catch (Exception) when (cancellationToken.IsCancellationRequested)
		{
		}
	}

	private async Task StoreAsync(VoiceSegment segment, CancellationToken cancellationToken)
	{
		while (true)
		{
			try
			{
				using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				timeout.CancelAfter(UploadTimeout);
				using var content = new MemoryStream(segment.Content, writable: false);
				await _storage.UploadAsync(segment.ObjectKey, content, "application/octet-stream", timeout.Token);
				lock (_lock)
				{
					_waitingBytes -= segment.Content.Length;
				}

				return;
			}
			catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
			{
				_logger.LogWarning(ex, "Nie udało się zapisać fragmentu nagrania {ObjectKey}, ponawiam", segment.ObjectKey);
				await Task.Delay(_retryDelay, cancellationToken);
			}
		}
	}

	private sealed record Batch(DateTime CutAtUtc, IReadOnlyList<VoiceSegment> Segments);

	#endregion
}
