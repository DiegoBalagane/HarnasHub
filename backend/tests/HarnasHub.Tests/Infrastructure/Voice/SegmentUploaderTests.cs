using HarnasHub.Infrastructure.Voice;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace HarnasHub.Tests.Infrastructure.Voice;

public class SegmentUploaderTests
{
	#region Private Fields

	private static readonly DateTime Cut = new(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc);
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Waits_for_a_store_that_does_not_answer_and_then_catches_up()
	{
		await using var uploader = Create();
		_storage.ThrowOnUpload = new IOException();
		uploader.Enqueue(Cut, [new VoiceSegment("voice/a", [1])]);
		uploader.Enqueue(Cut.AddSeconds(30), [new VoiceSegment("voice/b", [2])]);

		Assert.False(await uploader.DrainAsync(TimeSpan.FromMilliseconds(100), CancellationToken.None));
		Assert.Null(uploader.StoredUntilUtc);

		_storage.ThrowOnUpload = null;

		Assert.True(await uploader.DrainAsync(TimeSpan.FromSeconds(10), CancellationToken.None));
		Assert.Equal(Cut.AddSeconds(30), uploader.StoredUntilUtc);
		Assert.Equal(["voice/a", "voice/b"], _storage.Objects.Keys.Order());
	}

	[Fact]
	public async Task A_cut_without_sound_still_moves_the_stored_moment()
	{
		await using var uploader = Create();

		uploader.Enqueue(Cut, []);

		Assert.True(await uploader.DrainAsync(TimeSpan.FromSeconds(10), CancellationToken.None));
		Assert.Equal(Cut, uploader.StoredUntilUtc);
	}

	[Fact]
	public async Task Reports_that_too_much_is_waiting()
	{
		await using var uploader = Create();
		_storage.ThrowOnUpload = new IOException();

		uploader.Enqueue(Cut, [new VoiceSegment("voice/a", new byte[SegmentUploader.MaxWaitingBytes])]);
		Assert.False(uploader.IsOverflowing);
		uploader.Enqueue(Cut, [new VoiceSegment("voice/b", [1])]);
		Assert.True(uploader.IsOverflowing);
	}

	#endregion

	#region Private Methods

	private SegmentUploader Create() => new(_storage, NullLogger.Instance, TimeSpan.FromMilliseconds(10));

	#endregion
}
