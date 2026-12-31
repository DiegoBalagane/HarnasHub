#region Usings

using System.Buffers.Binary;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Header of one Ogg page: where the stream stands after it and how to write the next one.</summary>
internal readonly record struct OggPage(byte Flags, long Granule, uint Serial, uint Number, int LacingCount)
{
	#region Public Fields

	/// <summary>Length of the fixed part of a page header.</summary>
	public const int HeaderLength = 27;

	/// <summary>Flag of the first page of a stream.</summary>
	public const byte FirstPage = 0x02;

	/// <summary>Flag of the last page of a stream.</summary>
	public const byte LastPage = 0x04;

	#endregion

	#region Public Methods

	/// <summary>Reads the fixed part of a header.</summary>
	public static OggPage Parse(ReadOnlySpan<byte> header)
	{
		if (header.Length < HeaderLength || !header.StartsWith("OggS"u8))
		{
			throw new InvalidDataException("Uszkodzony plik nagrania: brak nagłówka strony Ogg.");
		}

		return new OggPage(
			header[5],
			BinaryPrimitives.ReadInt64LittleEndian(header[6..]),
			BinaryPrimitives.ReadUInt32LittleEndian(header[14..]),
			BinaryPrimitives.ReadUInt32LittleEndian(header[18..]),
			header[26]);
	}

	/// <summary>The last page of a segment, which always holds whole pages.</summary>
	public static OggPage LastOf(ReadOnlySpan<byte> segment)
	{
		while (true)
		{
			var page = Parse(segment);
			var length = HeaderLength + page.LacingCount;
			foreach (var lace in segment.Slice(HeaderLength, page.LacingCount))
			{
				length += lace;
			}

			if (length >= segment.Length)
			{
				return page;
			}

			segment = segment[length..];
		}
	}

	#endregion
}
