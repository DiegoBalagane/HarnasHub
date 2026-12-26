#region Usings

using System.Buffers.Binary;
using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Checks that a poster is a JPEG without an EXIF or XMP segment, where a location may hide.</summary>
public static class JpegPosterInspector
{
	#region Private Fields

	private const byte App1 = 0xE1;
	private const byte StartOfScan = 0xDA;

	#endregion

	#region Public Methods

	/// <summary>Walks the header segments up to the image data.</summary>
	public static ErrorOr<Success> Inspect(ReadOnlySpan<byte> data)
	{
		if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8 || data[^2] != 0xFF || data[^1] != 0xD9)
		{
			return NadeErrors.InvalidPoster("to nie jest plik JPEG");
		}

		for (var at = 2; at + 4 <= data.Length;)
		{
			if (data[at] != 0xFF)
			{
				break;
			}

			var marker = data[at + 1];
			if (marker == App1)
			{
				return NadeErrors.InvalidPoster("plik zawiera metadane EXIF");
			}

			if (marker == StartOfScan)
			{
				return Result.Success;
			}

			// A marker may be preceded by fill bytes.
			if (marker == 0xFF)
			{
				at++;
				continue;
			}

			int length = BinaryPrimitives.ReadUInt16BigEndian(data[(at + 2)..]);
			if (length < 2 || at + 2 + length > data.Length)
			{
				break;
			}

			at += 2 + length;
		}

		return NadeErrors.InvalidPoster("uszkodzony plik JPEG");
	}

	#endregion
}
