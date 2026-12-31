#region Usings

using HarnasHub.Application.Common;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>A piece of a track ready to be stored.</summary>
internal sealed record VoiceSegment(string ObjectKey, byte[] Content);

/// <summary>Counters of one track, as they go to the database.</summary>
internal sealed record TrackTotals(Guid Id, string DiscordId, int Packets, int Lost, long SizeBytes);

/// <summary>The tracks of a running recording, one per person however often they leave and return. Safe to call from the
/// network thread and the recording loop at once.</summary>
internal sealed class RecordingTracks(Guid recordingId, RecordingClock clock)
{
	#region Private Fields

	// Packets younger than this may still be reordered, so a cut leaves them for the next segment.
	private static readonly TimeSpan CutMargin = TimeSpan.FromSeconds(1);

	private readonly Lock _lock = new();
	private readonly Dictionary<string, Track> _tracks = [];
	private bool _closed;

	#endregion

	#region Public Methods

	/// <summary>Takes a packet of <paramref name="discordId"/>. A person gets a track with the first packet that carries
	/// sound.</summary>
	public void Add(string discordId, ReadOnlySpan<byte> opus, uint ssrc, ushort sequence, uint timestamp)
	{
		var arrival = clock.Samples;
		lock (_lock)
		{
			if (_closed || opus.IsEmpty)
			{
				return;
			}

			if (!_tracks.TryGetValue(discordId, out var track))
			{
				if (!OpusPacket.IsSpeech(opus))
				{
					return;
				}

				track = Track.New(discordId);
				_tracks.Add(discordId, track);
			}

			track.Recorder.Add(opus, ssrc, sequence, timestamp, arrival);
		}
	}

	/// <summary>Continues a track stored before a restart, whose last page is <paramref name="lastPage"/>.</summary>
	public void Restore(TrackTotals totals, OggPage lastPage, int nextSegment)
	{
		lock (_lock)
		{
			_tracks[totals.DiscordId] = Track.Resumed(totals, lastPage, nextSegment);
		}
	}

	/// <summary>Continues a track that was registered before a restart but had nothing stored yet.</summary>
	public void Restore(TrackTotals totals)
	{
		lock (_lock)
		{
			_tracks[totals.DiscordId] = Track.Registered(totals);
		}
	}

	/// <summary>Counters of every track.</summary>
	public IReadOnlyList<TrackTotals> Totals()
	{
		lock (_lock)
		{
			return _tracks.Values.Select(track => track.Totals).ToList();
		}
	}

	/// <summary>Takes what gathered since the last cut, for the tracks in <paramref name="registered"/>: the database must
	/// know a track before anything of it is stored.</summary>
	public IReadOnlyList<VoiceSegment> Cut(IReadOnlySet<Guid> registered)
	{
		lock (_lock)
		{
			var moment = Math.Max(0, clock.Samples - RecordingClock.ToSamples(CutMargin));
			return Take(registered, track => track.Recorder.CatchUp(moment));
		}
	}

	/// <summary>Stops taking packets, for good.</summary>
	public void Close()
	{
		lock (_lock)
		{
			_closed = true;
		}
	}

	/// <summary>The last cut of a closed recording that goes on after a restart: everything received, stream left open.</summary>
	public IReadOnlyList<VoiceSegment> Suspend(IReadOnlySet<Guid> registered)
	{
		lock (_lock)
		{
			var moment = clock.Samples;
			return Take(registered, track => track.Recorder.CatchUp(moment));
		}
	}

	/// <summary>The last cut of a closed recording that is over: every track ends at <paramref name="length"/>.</summary>
	public IReadOnlyList<VoiceSegment> Finish(IReadOnlySet<Guid> registered, TimeSpan length)
	{
		lock (_lock)
		{
			return Take(registered, track => track.Recorder.Finish(RecordingClock.ToSamples(length)));
		}
	}

	#endregion

	#region Private Methods

	private List<VoiceSegment> Take(IReadOnlySet<Guid> registered, Action<Track> write)
	{
		var segments = new List<VoiceSegment>();
		foreach (var track in _tracks.Values.Where(track => registered.Contains(track.Id)))
		{
			write(track);
			if (track.TakeBytes() is { Length: > 0 } content)
			{
				segments.Add(new VoiceSegment(StorageKeys.VoiceSegment(recordingId, track.Id, track.NextSegment++), content));
			}
		}

		return segments;
	}

	private sealed class Track
	{
		private readonly MemoryStream _output = new();
		private readonly TrackTotals _before;
		private long _taken;

		private Track(TrackTotals before, Func<Stream, OggOpusWriter> open, int nextSegment)
		{
			_before = before;
			Recorder = new TrackRecorder(open(_output));
			NextSegment = nextSegment;
		}

		public Guid Id => _before.Id;

		public TrackRecorder Recorder { get; }

		public int NextSegment { get; set; }

		public TrackTotals Totals => _before with
		{
			Packets = _before.Packets + Recorder.Packets,
			Lost = _before.Lost + Recorder.Lost,
			SizeBytes = _before.SizeBytes + _taken
		};

		public static Track New(string discordId) => Registered(new TrackTotals(Guid.NewGuid(), discordId, 0, 0, 0));

		public static Track Registered(TrackTotals totals) =>
			new(totals, output => new OggOpusWriter(output, BitConverter.ToUInt32(totals.Id.ToByteArray()), totals.DiscordId), 0);

		public static Track Resumed(TrackTotals totals, OggPage lastPage, int nextSegment) =>
			new(totals, output => OggOpusWriter.Resume(output, lastPage), nextSegment);

		public byte[] TakeBytes()
		{
			var content = _output.ToArray();
			_output.SetLength(0);
			_taken += content.Length;

			return content;
		}
	}

	#endregion
}
