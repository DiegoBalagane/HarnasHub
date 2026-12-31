#region Usings

using System.Buffers.Binary;
using System.Text;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Writes one logical Ogg stream of raw Opus packets, without transcoding. Only whole pages reach the output, so
/// what was written so far is always playable.</summary>
internal sealed class OggOpusWriter
{
	#region Private Fields

	// One second of 20 ms packets.
	private const int PacketsPerPage = 50;
	private const int MaxLacing = 255;
	private static readonly uint[] CrcTable = BuildCrcTable();
	private readonly Stream _output;
	private readonly uint _serial;
	private readonly List<byte> _lacing = [];
	private readonly MemoryStream _body = new();
	private uint _pageNumber;
	private int _packetsInPage;

	#endregion

	#region Constructors

	/// <summary>Starts a new stream and writes its two header pages.</summary>
	public OggOpusWriter(Stream output, uint serial, string discordId)
	{
		_output = output;
		_serial = serial;
		Add(Head());
		WritePage(OggPage.FirstPage);
		Add(Tags(discordId));
		WritePage(0);
	}

	private OggOpusWriter(Stream output, OggPage lastPage)
	{
		_output = output;
		_serial = lastPage.Serial;
		_pageNumber = lastPage.Number + 1;
		Position = lastPage.Granule;
	}

	#endregion

	#region Public Properties

	/// <summary>Samples written so far, which is also the position of the next packet.</summary>
	public long Position { get; private set; }

	#endregion

	#region Public Methods

	/// <summary>Continues a stream whose last stored page is <paramref name="lastPage"/>: <paramref name="output"/> receives
	/// the bytes that follow it.</summary>
	public static OggOpusWriter Resume(Stream output, OggPage lastPage) => new(output, lastPage);

	/// <summary>Adds one packet lasting <paramref name="samples"/>.</summary>
	public void Write(ReadOnlySpan<byte> packet, int samples)
	{
		if (_lacing.Count + packet.Length / 255 + 1 > MaxLacing)
		{
			WritePage(0);
		}

		Add(packet);
		Position += samples;
		if (++_packetsInPage >= PacketsPerPage)
		{
			WritePage(0);
		}
	}

	/// <summary>Adds silence until <paramref name="target"/>, to the nearest whole packet.</summary>
	public void FillTo(long target)
	{
		while (target - Position > OpusPacket.FrameSamples / 2)
		{
			Write(OpusPacket.Silence, OpusPacket.FrameSamples);
		}
	}

	/// <summary>Writes out the page in progress, if it holds anything.</summary>
	public void Flush()
	{
		if (_packetsInPage > 0)
		{
			WritePage(0);
		}
	}

	/// <summary>Writes the page that ends the stream.</summary>
	public void Finish() => WritePage(OggPage.LastPage);

	#endregion

	#region Private Methods

	private static byte[] Head()
	{
		var head = new byte[19];
		"OpusHead"u8.CopyTo(head);
		head[8] = 1;
		head[9] = 2;
		BinaryPrimitives.WriteUInt32LittleEndian(head.AsSpan(12), OpusPacket.SampleRate);

		return head;
	}

	private static byte[] Tags(string discordId)
	{
		var vendor = "HarnasHub"u8.ToArray();
		var comment = Encoding.UTF8.GetBytes($"DISCORD_ID={discordId}");
		using var tags = new MemoryStream();
		using var writer = new BinaryWriter(tags, Encoding.UTF8);
		writer.Write("OpusTags"u8);
		writer.Write(vendor.Length);
		writer.Write(vendor);
		writer.Write(1);
		writer.Write(comment.Length);
		writer.Write(comment);
		writer.Flush();

		return tags.ToArray();
	}

	private void Add(ReadOnlySpan<byte> packet)
	{
		var left = packet.Length;
		while (left >= 255)
		{
			_lacing.Add(255);
			left -= 255;
		}

		_lacing.Add((byte)left);
		_body.Write(packet);
	}

	private void WritePage(byte flags)
	{
		var page = new byte[OggPage.HeaderLength + _lacing.Count + (int)_body.Length];
		"OggS"u8.CopyTo(page);
		page[5] = flags;
		BinaryPrimitives.WriteInt64LittleEndian(page.AsSpan(6), Position);
		BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(14), _serial);
		BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(18), _pageNumber++);
		page[26] = (byte)_lacing.Count;
		_lacing.CopyTo(page, OggPage.HeaderLength);
		_body.GetBuffer().AsSpan(0, (int)_body.Length).CopyTo(page.AsSpan(OggPage.HeaderLength + _lacing.Count));

		uint crc = 0;
		foreach (var value in page)
		{
			crc = (crc << 8) ^ CrcTable[((crc >> 24) & 0xff) ^ value];
		}

		BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(22), crc);
		_output.Write(page);
		_lacing.Clear();
		_body.SetLength(0);
		_packetsInPage = 0;
	}

	private static uint[] BuildCrcTable()
	{
		var table = new uint[256];
		for (uint i = 0; i < 256; i++)
		{
			var value = i << 24;
			for (var bit = 0; bit < 8; bit++)
			{
				value = (value & 0x80000000) != 0 ? (value << 1) ^ 0x04c11db7 : value << 1;
			}

			table[i] = value;
		}

		return table;
	}

	#endregion
}
