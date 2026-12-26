#region Usings

using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.Shared;

/// <summary>Only a JPEG without EXIF passes as a poster.</summary>
public class JpegPosterInspectorTests
{
	#region Public Methods

	[Fact]
	public void Accepts_a_plain_jpeg() => Assert.False(JpegPosterInspector.Inspect(TestMp4.Jpeg()).IsError);

	[Fact]
	public void Refuses_exif() => Assert.True(JpegPosterInspector.Inspect(TestMp4.Jpeg(0xE1)).IsError);

	[Theory]
	[InlineData(new byte[0])]
	[InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
	[InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0xFF, 0xFF, 0xFF, 0xD9 })]
	[InlineData(new byte[] { 0xFF, 0xD8, 0x00, 0x00, 0xFF, 0xD9 })]
	public void Refuses_broken_data(byte[] data) => Assert.True(JpegPosterInspector.Inspect(data).IsError);

	#endregion
}
