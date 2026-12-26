#region Usings

using System.Buffers.Binary;
using System.Text;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>One box of an ISO media file: its four-letter type and the range of its body.</summary>
internal readonly record struct Mp4Box(string Type, int BodyStart, int BodyLength);

/// <summary>Bounds-checked reading of ISO media boxes; anything that does not fit its parent is rejected.</summary>
internal static class Mp4Boxes
{
	#region Public Methods

	/// <summary>Splits a range into boxes; null when a size is zero, too small, too large or there are too many.</summary>
	public static List<Mp4Box>? Read(ReadOnlySpan<byte> data, int start, int length, ref int budget)
	{
		var boxes = new List<Mp4Box>();
		var end = start + length;

		for (var at = start; at < end;)
		{
			if (--budget < 0 || end - at < 8)
			{
				return null;
			}

			ulong size = BinaryPrimitives.ReadUInt32BigEndian(data[at..]);
			var header = 8;
			if (size == 1)
			{
				if (end - at < 16)
				{
					return null;
				}

				size = BinaryPrimitives.ReadUInt64BigEndian(data[(at + 8)..]);
				header = 16;
			}

			if (size < (ulong)header || size > (ulong)(end - at))
			{
				return null;
			}

			boxes.Add(new Mp4Box(Encoding.Latin1.GetString(data.Slice(at + 4, 4)), at + header, (int)size - header));
			at += (int)size;
		}

		return boxes;
	}

	#endregion
}
