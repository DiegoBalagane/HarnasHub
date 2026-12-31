using HarnasHub.Infrastructure.Voice;

namespace HarnasHub.Tests.Infrastructure.Voice;

/// <summary>Reads an Ogg Opus stream back, independently of the code that wrote it.</summary>
internal static class OggReader
{
	#region Public Fields

	/// <summary>Position of the checksum in a page.</summary>
	public const int ChecksumOffset = 22;

	#endregion

	#region Public Methods

	/// <summary>A 20 ms packet that counts as speech; <paramref name="mark"/> tells it from the others.</summary>
	public static byte[] Speech(byte mark = 1) => [0xF8, mark, 2, 3, 4];

	/// <summary>Every page of the stream with the packets on it.</summary>
	public static List<(OggPage Header, byte[] Bytes, List<byte[]> Packets)> Pages(byte[] stream)
	{
		var pages = new List<(OggPage, byte[], List<byte[]>)>();
		for (var start = 0; start < stream.Length;)
		{
			var header = OggPage.Parse(stream.AsSpan(start));
			var position = start + OggPage.HeaderLength + header.LacingCount;
			var packets = new List<byte[]>();
			var length = 0;
			for (var i = 0; i < header.LacingCount; i++)
			{
				var lace = stream[start + OggPage.HeaderLength + i];
				length += lace;
				if (lace < 255)
				{
					packets.Add(stream[position..(position + length)]);
					position += length;
					length = 0;
				}
			}

			pages.Add((header, stream[start..position], packets));
			start = position;
		}

		return pages;
	}

	/// <summary>The speech packets of the stream in order, by the mark given to <see cref="Speech"/>.</summary>
	public static List<byte> Marks(byte[] stream) =>
		Pages(stream).Skip(2).SelectMany(page => page.Packets).Where(packet => packet.Length > 3).Select(packet => packet[1]).ToList();

	/// <summary>When there is speech, as pairs of milliseconds.</summary>
	public static async Task<IReadOnlyList<int>> SpeechAsync(byte[] stream) =>
		(await OggOpusScan.ReadAsync(new MemoryStream(stream), CancellationToken.None)).SpeechMs;

	/// <summary>The Ogg checksum of a page, computed bit by bit.</summary>
	public static uint Checksum(byte[] page)
	{
		uint crc = 0;
		for (var i = 0; i < page.Length; i++)
		{
			crc ^= (uint)(i is >= ChecksumOffset and < ChecksumOffset + 4 ? 0 : page[i]) << 24;
			for (var bit = 0; bit < 8; bit++)
			{
				crc = (crc & 0x80000000) != 0 ? (crc << 1) ^ 0x04c11db7 : crc << 1;
			}
		}

		return crc;
	}

	#endregion
}
