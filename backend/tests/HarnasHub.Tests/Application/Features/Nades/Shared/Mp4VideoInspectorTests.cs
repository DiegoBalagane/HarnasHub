#region Usings

using System.Buffers.Binary;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.Shared;

/// <summary>Damaged and crafted files must be refused without exceptions.</summary>
public class Mp4VideoInspectorTests
{
	#region Public Methods

	[Fact]
	public void Accepts_a_single_avc_track_with_the_index_first()
	{
		var result = Mp4VideoInspector.Inspect(new TestMp4().Build());

		Assert.False(result.IsError);
		Assert.Equal(new Mp4VideoInfo(10_000, 1280, 720), result.Value);
	}

	[Theory]
	[InlineData(1920, 1080)]
	[InlineData(1080, 1920)]
	public void Accepts_full_hd_in_either_orientation(int width, int height)
	{
		var result = Mp4VideoInspector.Inspect(new TestMp4 { Width = width, Height = height }.Build());

		Assert.False(result.IsError);
	}

	[Fact]
	public void Accepts_a_64_bit_box_size_and_a_portrait_frame()
	{
		var result = Mp4VideoInspector.Inspect(new TestMp4 { LargeMdatSize = true, Width = 720, Height = 1280 }.Build());

		Assert.False(result.IsError);
	}

	public static TheoryData<string, TestMp4> Refused => new()
	{
		{ "audio track", new TestMp4 { Audio = true } },
		{ "HEVC", new TestMp4 { Codec = "hvc1" } },
		{ "index at the end", new TestMp4 { MoovLast = true } },
		{ "too long", new TestMp4 { Frames = 31 * 30 + 1 } },
		{ "too long by the sample table only", new TestMp4 { Frames = 3000, HeaderDurationMs = 5000 } },
		{ "too long by the headers only", new TestMp4 { HeaderDurationMs = 90_000 } },
		{ "no frames", new TestMp4 { Frames = 0 } },
		{ "too wide", new TestMp4 { Width = 2560, Height = 1440 } },
		{ "one pixel too tall", new TestMp4 { Width = 1080, Height = 1921 } },
		{ "zero width", new TestMp4 { Width = 0 } },
		{ "user data", new TestMp4 { MoovExtra = "udta" } },
		{ "metadata", new TestMp4 { MoovExtra = "meta" } },
		{ "uuid at the top", new TestMp4 { TopExtra = "uuid" } },
		{ "fragment", new TestMp4 { TopExtra = "moof" } },
		{ "fragmented movie", new TestMp4 { MoovExtra = "mvex" } },
		{ "unknown top box", new TestMp4 { TopExtra = "skip" } },
	};

	[Theory]
	[MemberData(nameof(Refused))]
	public void Refuses(string reason, TestMp4 file)
	{
		var result = Mp4VideoInspector.Inspect(file.Build());

		Assert.True(result.IsError, reason);
		Assert.Equal("Nades.InvalidVideo", result.FirstError.Code);
	}

	[Theory]
	[InlineData(0u)]
	[InlineData(3u)]
	[InlineData(0xFFFFFFFFu)]
	[InlineData(0x7FFFFFFFu)]
	public void Refuses_a_box_size_that_does_not_fit(uint size)
	{
		var bytes = new TestMp4().Build();
		var ftypLength = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes);
		BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(ftypLength), size);

		Assert.True(Mp4VideoInspector.Inspect(bytes).IsError);
	}

	[Theory]
	[InlineData(ulong.MaxValue)]
	[InlineData(8ul)]
	public void Refuses_a_broken_64_bit_size(ulong size)
	{
		var bytes = new TestMp4 { LargeMdatSize = true }.Build();
		BinaryPrimitives.WriteUInt64BigEndian(bytes.AsSpan(bytes.Length - 64 - 8), size);

		Assert.True(Mp4VideoInspector.Inspect(bytes).IsError);
	}

	[Fact]
	public void Refuses_every_truncation_and_single_byte_corruption_without_throwing()
	{
		var bytes = new TestMp4().Build();

		for (var length = 0; length < bytes.Length - 72; length++)
		{
			Assert.True(Mp4VideoInspector.Inspect(bytes.AsSpan(0, length)).IsError);
		}

		foreach (var value in new byte[] { 0x00, 0x01, 0x7F, 0xFF })
		{
			for (var at = 0; at < bytes.Length; at++)
			{
				var broken = (byte[])bytes.Clone();
				broken[at] = value;
				_ = Mp4VideoInspector.Inspect(broken);
			}
		}
	}

	[Fact]
	public void Refuses_html_pretending_to_be_a_video()
	{
		var html = "<!doctype html><script>alert(1)</script>"u8;

		Assert.True(Mp4VideoInspector.Inspect(html).IsError);
	}

	[Fact]
	public void Refuses_a_flood_of_boxes()
	{
		var bytes = new TestMp4().Build().Concat(Enumerable.Range(0, 1000).SelectMany(_ => TestMp4.Box("free"))).ToArray();

		Assert.True(Mp4VideoInspector.Inspect(bytes).IsError);
	}

	#endregion
}
