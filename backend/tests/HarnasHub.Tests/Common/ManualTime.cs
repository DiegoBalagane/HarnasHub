namespace HarnasHub.Tests.Common;

/// <summary>Clock that moves only when a test tells it to.</summary>
public sealed class ManualTime : TimeProvider
{
	#region Private Fields

	private static readonly DateTimeOffset Origin = new(2026, 12, 31, 18, 0, 0, TimeSpan.Zero);
	private TimeSpan _elapsed;

	#endregion

	#region Public Properties

	/// <inheritdoc />
	public override long TimestampFrequency => TimeSpan.TicksPerSecond;

	/// <summary>Current time of day.</summary>
	public DateTime UtcNow => GetUtcNow().UtcDateTime;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public override DateTimeOffset GetUtcNow() => Origin + _elapsed;

	/// <inheritdoc />
	public override long GetTimestamp() => _elapsed.Ticks;

	/// <summary>Moves the clock forward.</summary>
	public void Advance(double seconds) => _elapsed += TimeSpan.FromSeconds(seconds);

	#endregion
}
