using HarnasHub.Infrastructure.Voice;

namespace HarnasHub.Tests.Infrastructure.Voice;

public class OggOpusWriterTests
{
	#region Private Fields

	private const int Frame = 960;

	#endregion

	#region Public Methods

	[Fact]
	public async Task Segments_written_across_a_restart_join_into_one_valid_stream()
	{
		var first = new MemoryStream();
		var writer = new OggOpusWriter(first, 7, "123");
		writer.Write(OggReader.Speech(), Frame);
		writer.FillTo(48000);
		writer.Flush();

		var second = new MemoryStream();
		var resumed = OggOpusWriter.Resume(second, OggPage.LastOf(first.ToArray()));
		Assert.Equal(48000, resumed.Position);
		resumed.FillTo(96000);
		resumed.Write(OggReader.Speech(), Frame);
		resumed.Finish();

		byte[] stream = [.. first.ToArray(), .. second.ToArray()];
		var pages = OggReader.Pages(stream);
		Assert.Equal(Enumerable.Range(0, pages.Count).Select(n => (uint)n), pages.Select(page => page.Header.Number));
		Assert.All(pages, page => Assert.Equal(7u, page.Header.Serial));
		Assert.All(pages, page => Assert.Equal(
			OggReader.Checksum(page.Bytes), BitConverter.ToUInt32(page.Bytes, OggReader.ChecksumOffset)));
		Assert.Equal(96000 + Frame, pages[^1].Header.Granule);
		Assert.Equal([0, 20, 2000, 2020], await OggReader.SpeechAsync(stream));
	}

	[Fact]
	public void Only_the_first_and_last_page_carry_the_flags_of_the_stream_ends()
	{
		var output = new MemoryStream();
		var writer = new OggOpusWriter(output, 1, "123");
		writer.FillTo(48000 * 3);
		writer.Finish();

		var flags = OggReader.Pages(output.ToArray()).Select(page => page.Header.Flags).ToList();

		Assert.Equal(OggPage.FirstPage, flags[0]);
		Assert.Equal(OggPage.LastPage, flags[^1]);
		Assert.All(flags.Skip(1).SkipLast(1), flag => Assert.Equal(0, flag));
	}

	[Fact]
	public void Long_packets_come_back_whole()
	{
		var output = new MemoryStream();
		var writer = new OggOpusWriter(output, 1, "123");
		var packets = new[] { 254, 255, 256, 1275 }.Select(length => Enumerable.Repeat((byte)0xF8, length).ToArray()).ToList();
		for (var i = 0; i < 60; i++)
		{
			writer.Write(packets[i % packets.Count], Frame);
		}

		writer.Finish();

		var read = OggReader.Pages(output.ToArray()).Skip(2).SelectMany(page => page.Packets).Select(packet => packet.Length);
		Assert.Equal(Enumerable.Range(0, 60).Select(i => packets[i % packets.Count].Length), read);
	}

	[Fact]
	public async Task A_stream_without_its_end_is_reported_as_unfinished()
	{
		var output = new MemoryStream();
		var writer = new OggOpusWriter(output, 1, "123");
		writer.FillTo(48000);
		writer.Flush();

		var scan = await OggOpusScan.ReadAsync(new MemoryStream(output.ToArray()), CancellationToken.None);

		Assert.False(scan.IsFinished);
		Assert.Equal(48000, scan.LastPage.Granule);
	}

	#endregion
}
