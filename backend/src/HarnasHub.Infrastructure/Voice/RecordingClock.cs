namespace HarnasHub.Infrastructure.Voice;

/// <summary>Time since second 0 of a recording. Runs on the monotonic clock, so a corrected system time does not tear
/// the tracks apart; after a restart it continues from the stored start.</summary>
internal sealed class RecordingClock(TimeProvider time, DateTime startedAtUtc)
{
	#region Private Fields

	private readonly TimeSpan _before = time.GetUtcNow().UtcDateTime - startedAtUtc;
	private readonly long _origin = time.GetTimestamp();

	#endregion

	#region Public Properties

	/// <summary>Time since the recording started.</summary>
	public TimeSpan Elapsed => _before + time.GetElapsedTime(_origin);

	/// <summary>The same in samples.</summary>
	public long Samples => ToSamples(Elapsed);

	/// <summary>The same as the time of day.</summary>
	public DateTime UtcNow => startedAtUtc + Elapsed;

	#endregion

	#region Public Methods

	/// <summary>Converts a duration to samples.</summary>
	public static long ToSamples(TimeSpan duration) => duration.Ticks * OpusPacket.SampleRate / TimeSpan.TicksPerSecond;

	#endregion
}
