namespace HarnasHub.Infrastructure.Voice;

/// <summary>What can be told about an Opus packet without decoding it.</summary>
internal static class OpusPacket
{
	#region Public Fields

	/// <summary>Samples per second on every Opus clock.</summary>
	public const int SampleRate = 48000;

	/// <summary>Samples of the usual 20 ms packet.</summary>
	public const int FrameSamples = 960;

	#endregion

	#region Private Fields

	// Discord closes an utterance with packets of this size; anything longer carries sound.
	private const int SilenceLength = 3;
	private static readonly int[] SilkSamples = [480, 960, 1920, 2880];
	private static readonly int[] HybridSamples = [480, 960];
	private static readonly int[] CeltSamples = [120, 240, 480, 960];

	#endregion

	#region Public Properties

	/// <summary>20 ms of silence.</summary>
	public static ReadOnlySpan<byte> Silence => [0xF8, 0xFF, 0xFE];

	#endregion

	#region Public Methods

	/// <summary>Whether the packet carries more than silence.</summary>
	public static bool IsSpeech(ReadOnlySpan<byte> packet) => packet.Length > SilenceLength;

	/// <summary>Duration from the packet's first byte (RFC 6716, section 3.1).</summary>
	public static int SamplesOf(ReadOnlySpan<byte> packet)
	{
		if (packet.IsEmpty)
		{
			return FrameSamples;
		}

		var config = packet[0] >> 3;
		var frame = config < 12 ? SilkSamples[config & 3] : config < 16 ? HybridSamples[config & 1] : CeltSamples[config & 3];
		var count = (packet[0] & 3) switch
		{
			0 => 1,
			3 => packet.Length > 1 ? packet[1] & 0x3f : 1,
			_ => 2
		};

		return frame * count;
	}

	#endregion
}
