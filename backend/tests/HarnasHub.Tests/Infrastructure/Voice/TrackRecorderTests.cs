using HarnasHub.Infrastructure.Voice;

namespace HarnasHub.Tests.Infrastructure.Voice;

public class TrackRecorderTests
{
	#region Private Fields

	private const int Frame = 960;
	private const int Second = 48000;
	private readonly MemoryStream _output = new();
	private readonly TrackRecorder _recorder;

	#endregion

	#region Constructors

	public TrackRecorderTests() => _recorder = new TrackRecorder(new OggOpusWriter(_output, 1, "123"));

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_pause_becomes_silence_of_the_same_length()
	{
		Add(sequence: 10, timestamp: 5000, arrival: Second);
		Add(sequence: 11, timestamp: 5000 + 2 * Second, arrival: 3 * Second);

		Assert.Equal([980, 1000, 2980, 3000], await SpeechAsync(4 * Second));
		Assert.Equal(4 * Second, _recorder.Position);
	}

	[Fact]
	public async Task Uneven_arrival_does_not_tear_continuous_speech()
	{
		for (var i = 0; i < 100; i++)
		{
			Add((ushort)i, (uint)(i * Frame), (i + 1) * Frame + i % 2 * 3000);
		}

		Assert.Equal([0, 2000], await SpeechAsync(2 * Second));
	}

	[Fact]
	public async Task A_sender_clock_that_drifted_away_gives_way_to_arrival_time()
	{
		Add(sequence: 0, timestamp: 0, arrival: Frame);
		Add(sequence: 1, timestamp: Frame, arrival: Second + Frame);

		Assert.Equal([0, 20, 1000, 1020], await SpeechAsync(2 * Second));
	}

	[Fact]
	public async Task A_person_who_left_and_returned_lands_at_the_time_of_return()
	{
		Add(sequence: 500, timestamp: 900_000, arrival: Frame);
		Add(sequence: 3, timestamp: 77, arrival: 2 * Second, ssrc: 2);

		Assert.Equal([0, 20, 1980, 2000], await SpeechAsync(2 * Second));
		Assert.Equal(0, _recorder.Lost);
	}

	[Fact]
	public async Task Overflow_of_the_packet_number_is_not_a_loss()
	{
		ushort[] sequences = [65534, 65535, 0, 1];
		for (var i = 0; i < sequences.Length; i++)
		{
			Add(sequences[i], (uint)(i * Frame), (i + 1) * Frame);
		}

		Assert.Equal([0, 80], await SpeechAsync(Second));
		Assert.Equal((4, 0), (_recorder.Packets, _recorder.Lost));
	}

	[Fact]
	public async Task Overflow_of_the_timestamp_keeps_speech_continuous()
	{
		Add(sequence: 0, timestamp: uint.MaxValue - Frame + 1, arrival: Frame);
		Add(sequence: 1, timestamp: 0, arrival: 2 * Frame + 2000);

		Assert.Equal([0, 40], await SpeechAsync(Second));
	}

	[Fact]
	public void Swapped_packets_are_put_back_in_order()
	{
		foreach (var i in new[] { 0, 2, 1, 3 })
		{
			Add((ushort)i, (uint)(i * Frame), (i + 1) * Frame, mark: (byte)(i + 1));
		}

		_recorder.Finish(Second);

		Assert.Equal([1, 2, 3, 4], OggReader.Marks(_output.ToArray()));
		Assert.Equal(0, _recorder.Lost);
	}

	[Fact]
	public void A_repeated_packet_is_written_once()
	{
		Add(sequence: 0, timestamp: 0, arrival: Frame);
		Add(sequence: 0, timestamp: 0, arrival: Frame);

		_recorder.Finish(Second);

		Assert.Single(OggReader.Marks(_output.ToArray()));
	}

	[Fact]
	public async Task Missing_packets_are_counted_and_leave_the_rest_in_place()
	{
		Add(sequence: 0, timestamp: 0, arrival: Frame);
		Add(sequence: 20, timestamp: 20 * Frame, arrival: 21 * Frame);

		Assert.Equal([0, 20, 400, 420], await SpeechAsync(Second));
		Assert.Equal((2, 19), (_recorder.Packets, _recorder.Lost));
	}

	[Fact]
	public void Catching_up_leaves_recent_packets_for_later()
	{
		Add(sequence: 0, timestamp: 0, arrival: Frame);
		Add(sequence: 1, timestamp: 2 * Second, arrival: 2 * Second + Frame, mark: 2);

		_recorder.CatchUp(Second);

		Assert.Equal([1], OggReader.Marks(_output.ToArray()));
	}

	#endregion

	#region Private Methods

	private void Add(ushort sequence, uint timestamp, long arrival, uint ssrc = 1, byte mark = 1) =>
		_recorder.Add(OggReader.Speech(mark), ssrc, sequence, timestamp, arrival);

	private Task<IReadOnlyList<int>> SpeechAsync(long end)
	{
		_recorder.Finish(end);
		return OggReader.SpeechAsync(_output.ToArray());
	}

	#endregion
}
