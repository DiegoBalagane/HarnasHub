namespace HarnasHub.Infrastructure.Voice;

/// <summary>Puts one person's packets on the shared time axis. Pauses are filled with silence, so sample N is the same
/// moment in every track.</summary>
internal sealed class TrackRecorder(OggOpusWriter writer)
{
	#region Private Fields

	private const int ReorderWindow = 8;

	// How far the sender's clock may sit from arrival time before the track returns to arrival time (150 ms).
	private const int Tolerance = 7200;

	// A longer hole in the numbering is a restarted counter rather than that many lost packets.
	private const int MaxLostAtOnce = 1000;

	private readonly SortedList<long, Pending> _pending = [];
	private long _lastSequence = -1;
	private long _writtenSequence = -1;
	private uint _writtenTimestamp;
	private long _writtenPosition;
	private uint? _ssrc;

	#endregion

	#region Public Properties

	/// <summary>Packets received.</summary>
	public int Packets { get; private set; }

	/// <summary>Packets missing from the numbering.</summary>
	public int Lost { get; private set; }

	/// <summary>Samples written so far.</summary>
	public long Position => writer.Position;

	#endregion

	#region Public Methods

	/// <summary>Takes a packet that arrived <paramref name="arrival"/> samples after the recording started.</summary>
	public void Add(ReadOnlySpan<byte> opus, uint ssrc, ushort sequence, uint timestamp, long arrival)
	{
		if (_ssrc != ssrc)
		{
			// The person left and came back: the new numbering is unrelated, only arrival time links the two.
			WritePending();
			_lastSequence = _writtenSequence = -1;
			_ssrc = ssrc;
		}

		Packets++;
		var extended = Extend(sequence);
		if (extended <= _writtenSequence || !_pending.TryAdd(extended, new Pending(opus.ToArray(), timestamp, arrival)))
		{
			return;
		}

		while (_pending.Count > ReorderWindow)
		{
			WriteFirst();
		}
	}

	/// <summary>Writes everything that arrived before <paramref name="moment"/> and silence up to it, in whole pages.</summary>
	public void CatchUp(long moment)
	{
		while (_pending.Count > 0 && _pending.Values[0].Arrival < moment)
		{
			WriteFirst();
		}

		if (_pending.Count == 0)
		{
			writer.FillTo(moment);
		}

		writer.Flush();
	}

	/// <summary>Ends the track at <paramref name="end"/>.</summary>
	public void Finish(long end)
	{
		WritePending();
		writer.FillTo(end);
		writer.Finish();
	}

	#endregion

	#region Private Methods

	private void WritePending()
	{
		while (_pending.Count > 0)
		{
			WriteFirst();
		}
	}

	private void WriteFirst()
	{
		var sequence = _pending.Keys[0];
		var packet = _pending.Values[0];
		_pending.RemoveAt(0);

		var samples = OpusPacket.SamplesOf(packet.Data);
		var target = Math.Max(0, packet.Arrival - samples);
		if (_writtenSequence >= 0)
		{
			var bySender = _writtenPosition + unchecked((int)(packet.Timestamp - _writtenTimestamp));
			if (Math.Abs(bySender - target) <= Tolerance)
			{
				target = bySender;
			}

			Lost += (int)Math.Min(sequence - _writtenSequence - 1, MaxLostAtOnce);
		}

		writer.FillTo(target);
		writer.Write(packet.Data, samples);
		_writtenPosition = target;
		_writtenTimestamp = packet.Timestamp;
		_writtenSequence = sequence;
	}

	/// <summary>Turns the 16-bit number, which wraps every 22 minutes of speech, into one that only grows.</summary>
	private long Extend(ushort sequence)
	{
		if (_lastSequence < 0)
		{
			return _lastSequence = sequence + 65536L;
		}

		var value = _lastSequence + (short)(sequence - (ushort)_lastSequence);
		_lastSequence = Math.Max(_lastSequence, value);

		return value;
	}

	private sealed record Pending(byte[] Data, uint Timestamp, long Arrival);

	#endregion
}
