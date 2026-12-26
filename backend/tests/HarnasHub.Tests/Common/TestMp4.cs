#region Usings

using System.Buffers.Binary;
using System.Text;

#endregion

namespace HarnasHub.Tests.Common;

/// <summary>Builds MP4 files box by box, so tests need no video files in the repository.</summary>
public class TestMp4
{
	#region Public Properties

	public string Codec { get; init; } = "avc1";
	public int Width { get; init; } = 1280;
	public int Height { get; init; } = 720;
	public uint Frames { get; init; } = 300;
	public uint? HeaderDurationMs { get; init; }
	public bool Audio { get; init; }
	public bool MoovLast { get; init; }
	public bool LargeMdatSize { get; init; }

	/// <summary>Extra box placed inside moov.</summary>
	public string? MoovExtra { get; init; }

	/// <summary>Extra box placed at the top level.</summary>
	public string? TopExtra { get; init; }

	#endregion

	#region Public Methods

	public byte[] Build()
	{
		var ftyp = Box("ftyp", Encoding.ASCII.GetBytes("isom\0\0\u0002\0isomavc1"));
		var tracks = new List<byte[]> { Track("vide", Codec) };
		if (Audio)
		{
			tracks.Add(Track("soun", "mp4a"));
		}

		var children = new List<byte[]> { Box("mvhd", Header(HeaderDurationMs ?? (Frames * 1000 / 30))) };
		children.AddRange(tracks);
		if (MoovExtra is not null)
		{
			children.Add(Box(MoovExtra, new byte[8]));
		}

		var moov = Box("moov", [.. children]);
		var mdat = LargeMdatSize ? LargeBox("mdat", new byte[64]) : Box("mdat", new byte[64]);
		var parts = MoovLast ? new List<byte[]> { ftyp, mdat, moov } : [ftyp, moov, mdat];
		if (TopExtra is not null)
		{
			parts.Add(Box(TopExtra, new byte[8]));
		}

		return Join(parts);
	}

	/// <summary>One box with a 32-bit size.</summary>
	public static byte[] Box(string type, params byte[][] body)
	{
		var content = Join(body);
		var box = new byte[8 + content.Length];
		BinaryPrimitives.WriteUInt32BigEndian(box, (uint)box.Length);
		Encoding.ASCII.GetBytes(type, box.AsSpan(4));
		content.CopyTo(box, 8);
		return box;
	}

	/// <summary>A minimal JPEG: start, one header segment, scan, end.</summary>
	public static byte[] Jpeg(byte headerMarker = 0xE0) =>
		[0xFF, 0xD8, 0xFF, headerMarker, 0x00, 0x04, 0x00, 0x00, 0xFF, 0xDA, 0x00, 0x02, 0x11, 0xFF, 0xD9];

	#endregion

	#region Private Methods

	private static byte[] LargeBox(string type, byte[] body)
	{
		var box = new byte[16 + body.Length];
		BinaryPrimitives.WriteUInt32BigEndian(box, 1);
		Encoding.ASCII.GetBytes(type, box.AsSpan(4));
		BinaryPrimitives.WriteUInt64BigEndian(box.AsSpan(8), (ulong)box.Length);
		body.CopyTo(box, 16);
		return box;
	}

	private static byte[] Join(IEnumerable<byte[]> parts) => parts.SelectMany(part => part).ToArray();

	private static byte[] Words(params uint[] values)
	{
		var bytes = new byte[values.Length * 4];
		for (var i = 0; i < values.Length; i++)
		{
			BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(i * 4), values[i]);
		}

		return bytes;
	}

	// Version 0 movie or media header with a millisecond timescale.
	private static byte[] Header(uint durationMs) => Words(0, 0, 0, 1000, durationMs);

	private byte[] Track(string handler, string codec)
	{
		var entry = new byte[78];
		BinaryPrimitives.WriteUInt16BigEndian(entry.AsSpan(24), (ushort)Width);
		BinaryPrimitives.WriteUInt16BigEndian(entry.AsSpan(26), (ushort)Height);
		var durationMs = Frames * 1000 / 30;

		// Samples last 100 units of a 3000 Hz media clock: 30 fps.
		var mdhd = Words(0, 0, 0, 3000, HeaderDurationMs is { } header ? header * 3 : Frames * 100);
		var stbl = Box("stbl",
			Box("stsd", Words(0, 1), Box(codec, entry, Box("avcC", new byte[8]))),
			Box("stts", Words(0, 1, Frames, 100)));

		return Box("trak",
			Box("tkhd", new byte[84]),
			Box("mdia",
				Box("mdhd", mdhd),
				Box("hdlr", Words(0, 0), Encoding.ASCII.GetBytes(handler), new byte[13]),
				Box("minf", stbl)));
	}

	#endregion
}
