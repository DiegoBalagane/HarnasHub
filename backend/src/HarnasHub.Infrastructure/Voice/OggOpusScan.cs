namespace HarnasHub.Infrastructure.Voice;

/// <summary>What one pass over a finished track tells: when the person spoke and where the stream stops.</summary>
internal sealed record OggOpusScan(OggPage LastPage, IReadOnlyList<int> SpeechMs)
{
	#region Private Fields

	// A shorter pause belongs to the same utterance (300 ms).
	private const long PauseSamples = 14400;

	// Two header pages precede the sound.
	private const int HeaderPages = 2;

	#endregion

	#region Public Properties

	/// <summary>Whether the stream was closed properly, not cut off by a crash.</summary>
	public bool IsFinished => (LastPage.Flags & OggPage.LastPage) != 0;

	#endregion

	#region Public Methods

	/// <summary>Reads the whole stream from its current position.</summary>
	public static async Task<OggOpusScan> ReadAsync(Stream stream, CancellationToken cancellationToken)
	{
		var header = new byte[OggPage.HeaderLength];
		var lacing = new byte[255];
		var body = new byte[255 * 255];
		var speech = new List<(long Start, long End)>();
		OggPage? last = null;

		for (var pages = 0; await stream.ReadAtLeastAsync(header, header.Length, false, cancellationToken) is var read and > 0; pages++)
		{
			var page = OggPage.Parse(header.AsSpan(0, read));
			await stream.ReadExactlyAsync(lacing.AsMemory(0, page.LacingCount), cancellationToken);
			var length = lacing.AsSpan(0, page.LacingCount).ToArray().Sum(lace => lace);
			await stream.ReadExactlyAsync(body.AsMemory(0, length), cancellationToken);

			if (pages >= HeaderPages)
			{
				CollectSpeech(lacing.AsSpan(0, page.LacingCount), body, last?.Granule ?? 0, speech);
			}

			last = page;
		}

		return new OggOpusScan(
			last ?? throw new InvalidDataException("Plik nagrania jest pusty."),
			speech.SelectMany(part => new[] { ToMs(part.Start), ToMs(part.End) }).ToList());
	}

	/// <summary>Position of a sample on the time axis.</summary>
	public static int ToMs(long samples) => (int)(samples * 1000 / OpusPacket.SampleRate);

	#endregion

	#region Private Methods

	private static void CollectSpeech(ReadOnlySpan<byte> lacing, ReadOnlySpan<byte> body, long position, List<(long Start, long End)> speech)
	{
		var length = 0;
		foreach (var lace in lacing)
		{
			length += lace;
			if (lace == 255)
			{
				continue;
			}

			var packet = body[..length];
			var end = position + OpusPacket.SamplesOf(packet);
			if (OpusPacket.IsSpeech(packet))
			{
				if (speech.Count > 0 && position - speech[^1].End < PauseSamples)
				{
					speech[^1] = (speech[^1].Start, end);
				}
				else
				{
					speech.Add((position, end));
				}
			}

			position = end;
			body = body[length..];
			length = 0;
		}
	}

	#endregion
}
