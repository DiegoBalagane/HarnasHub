#region Usings

using System.Buffers.Binary;
using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>What the server accepts about a grenade video.</summary>
public record Mp4VideoInfo(int DurationMs, int Width, int Height);

/// <summary>Checks the structure of an uploaded MP4: one H.264 video track, no sound, no metadata boxes, index before
/// the data. It reads box headers only and never decodes frames; the browser's decoder is the last barrier.</summary>
public static class Mp4VideoInspector
{
	#region Public Fields

	/// <summary>Longest side of a frame.</summary>
	public const int MaxSide = 1280;

	/// <summary>Longest accepted film; the client trims to 30 s and rounding may add part of a second.</summary>
	public const int MaxDurationMs = 31_000;

	#endregion

	#region Private Fields

	private const int MaxBoxes = 512;
	private const int MaxDepth = 8;

	// Fixed part of a visual sample entry, before its child boxes.
	private const int SampleEntryLength = 78;

	private static readonly string[] TopLevel = ["ftyp", "moov", "mdat", "free"];
	private static readonly string[] Containers = ["moov", "trak", "mdia", "minf", "stbl", "dinf", "edts"];

	// Metadata (where a phone or recorder may put a location) and fragmented files.
	private static readonly string[] Forbidden = ["udta", "meta", "uuid", "moof", "mvex"];

	#endregion

	#region Public Methods

	/// <summary>Returns duration and frame size, or the reason the file is refused.</summary>
	public static ErrorOr<Mp4VideoInfo> Inspect(ReadOnlySpan<byte> data)
	{
		var budget = MaxBoxes;
		var top = Mp4Boxes.Read(data, 0, data.Length, ref budget);
		if (top is null || top.Count == 0 || top[0].Type != "ftyp")
		{
			return NadeErrors.InvalidVideo("to nie jest poprawny plik MP4");
		}

		if (top.Any(box => !TopLevel.Contains(box.Type)) || top.Count(box => box.Type == "ftyp") != 1)
		{
			return NadeErrors.InvalidVideo("plik zawiera niedozwolone dane");
		}

		var moovIndex = top.FindIndex(box => box.Type == "moov");
		var mdatIndex = top.FindIndex(box => box.Type == "mdat");
		if (top.Count(box => box.Type == "moov") != 1 || mdatIndex < 0 || moovIndex > mdatIndex
			|| top.All(box => box.Type != "mdat" || box.BodyLength == 0))
		{
			return NadeErrors.InvalidVideo("nieprawidłowy układ pliku");
		}

		var tree = new List<(string Path, Mp4Box Box)>();
		if (!Walk(data, top[moovIndex], "moov", 1, tree, ref budget))
		{
			return NadeErrors.InvalidVideo("uszkodzony indeks filmu albo metadane w pliku");
		}

		return InspectTrack(data, tree, ref budget);
	}

	#endregion

	#region Private Methods

	private static bool Walk(
		ReadOnlySpan<byte> data, Mp4Box box, string path, int depth, List<(string, Mp4Box)> tree, ref int budget)
	{
		var children = Mp4Boxes.Read(data, box.BodyStart, box.BodyLength, ref budget);
		if (children is null || depth > MaxDepth)
		{
			return false;
		}

		foreach (var child in children)
		{
			var childPath = $"{path}/{child.Type}";
			if (Forbidden.Contains(child.Type))
			{
				return false;
			}

			tree.Add((childPath, child));
			if (Containers.Contains(child.Type) && !Walk(data, child, childPath, depth + 1, tree, ref budget))
			{
				return false;
			}
		}

		return true;
	}

	private static ErrorOr<Mp4VideoInfo> InspectTrack(ReadOnlySpan<byte> data, List<(string Path, Mp4Box Box)> tree, ref int budget)
	{
		if (tree.Count(entry => entry.Path == "moov/trak") != 1
			|| !TrySingle(tree, "moov/trak/mdia/hdlr", out var handler) || handler.BodyLength < 12
			|| !data.Slice(handler.BodyStart + 8, 4).SequenceEqual("vide"u8))
		{
			return NadeErrors.InvalidVideo("dozwolona jest tylko jedna ścieżka wideo, bez dźwięku");
		}

		if (!TrySingle(tree, "moov/trak/mdia/minf/stbl/stsd", out var stsd) || stsd.BodyLength < 8
			|| BinaryPrimitives.ReadUInt32BigEndian(data[(stsd.BodyStart + 4)..]) != 1)
		{
			return NadeErrors.InvalidVideo("brak opisu obrazu");
		}

		var entries = Mp4Boxes.Read(data, stsd.BodyStart + 8, stsd.BodyLength - 8, ref budget);
		if (entries is not [{ Type: "avc1" } avc1] || avc1.BodyLength < SampleEntryLength)
		{
			return NadeErrors.InvalidVideo("obraz musi być zakodowany w H.264");
		}

		var extensions = Mp4Boxes.Read(data, avc1.BodyStart + SampleEntryLength, avc1.BodyLength - SampleEntryLength, ref budget);
		if (extensions is null || extensions.All(box => box.Type != "avcC") || extensions.Any(box => Forbidden.Contains(box.Type)))
		{
			return NadeErrors.InvalidVideo("obraz musi być zakodowany w H.264");
		}

		int width = BinaryPrimitives.ReadUInt16BigEndian(data[(avc1.BodyStart + 24)..]);
		int height = BinaryPrimitives.ReadUInt16BigEndian(data[(avc1.BodyStart + 26)..]);
		if (width is 0 or > MaxSide || height is 0 or > MaxSide)
		{
			return NadeErrors.InvalidVideo($"bok obrazu może mieć najwyżej {MaxSide} px");
		}

		return ReadDuration(data, tree) is { } duration
			? new Mp4VideoInfo(duration, width, height)
			: NadeErrors.InvalidVideo($"film musi trwać od ułamka sekundy do {MaxDurationMs / 1000} s");
	}

	// Takes the longest of the movie header, the track header and the sum of the sample table, which is what plays.
	private static int? ReadDuration(ReadOnlySpan<byte> data, List<(string Path, Mp4Box Box)> tree)
	{
		if (!TrySingle(tree, "moov/mvhd", out var mvhd) || !TrySingle(tree, "moov/trak/mdia/mdhd", out var mdhd)
			|| !TrySingle(tree, "moov/trak/mdia/minf/stbl/stts", out var stts)
			|| ReadHeader(data, mvhd) is not { } movie || ReadHeader(data, mdhd) is not { } media
			|| SumSamples(data, stts) is not { } samples)
		{
			return null;
		}

		var longest = UInt128.Max(
			Milliseconds(movie.Duration, movie.Timescale),
			UInt128.Max(Milliseconds(media.Duration, media.Timescale), Milliseconds(samples, media.Timescale)));

		return samples > 0 && longest > 0 && longest <= MaxDurationMs ? (int)longest : null;
	}

	private static (uint Timescale, ulong Duration)? ReadHeader(ReadOnlySpan<byte> data, Mp4Box box)
	{
		var body = data.Slice(box.BodyStart, box.BodyLength);
		var isLong = body.Length > 0 && body[0] == 1;
		if (body.Length < (isLong ? 32 : 20))
		{
			return null;
		}

		var timescale = BinaryPrimitives.ReadUInt32BigEndian(body[(isLong ? 20 : 12)..]);
		var duration = isLong
			? BinaryPrimitives.ReadUInt64BigEndian(body[24..])
			: BinaryPrimitives.ReadUInt32BigEndian(body[16..]);

		return timescale == 0 ? null : (timescale, duration);
	}

	private static ulong? SumSamples(ReadOnlySpan<byte> data, Mp4Box stts)
	{
		var body = data.Slice(stts.BodyStart, stts.BodyLength);
		if (body.Length < 8)
		{
			return null;
		}

		var count = BinaryPrimitives.ReadUInt32BigEndian(body[4..]);
		if (count > (uint)(body.Length - 8) / 8)
		{
			return null;
		}

		UInt128 total = 0;
		for (var i = 0; i < count; i++)
		{
			total += (UInt128)BinaryPrimitives.ReadUInt32BigEndian(body[(8 + (i * 8))..])
				* BinaryPrimitives.ReadUInt32BigEndian(body[(12 + (i * 8))..]);
		}

		return total <= ulong.MaxValue ? (ulong)total : null;
	}

	private static UInt128 Milliseconds(ulong duration, uint timescale) =>
		((UInt128)duration * 1000 + timescale - 1) / timescale;

	private static bool TrySingle(List<(string Path, Mp4Box Box)> tree, string path, out Mp4Box box)
	{
		var matches = tree.Where(entry => entry.Path == path).Take(2).ToList();
		box = matches.Count == 1 ? matches[0].Box : default;
		return matches.Count == 1;
	}

	#endregion
}
