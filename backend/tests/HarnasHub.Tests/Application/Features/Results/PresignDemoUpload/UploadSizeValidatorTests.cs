using FluentValidation.TestHelper;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.AnalysisBoards.PresignBoardImageUpload;
using HarnasHub.Application.Features.Results.PresignDemoUpload;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Results.PresignDemoUpload;

public class UploadSizeValidatorTests
{
	#region Public Methods

	[Theory]
	[InlineData(0, false)]
	[InlineData(1, true)]
	[InlineData(UploadLimits.MaxDemoBytes, true)]
	[InlineData(UploadLimits.MaxDemoBytes + 1, false)]
	public void Should_cap_a_demo_upload(long size, bool valid) =>
		Assert.Equal(valid, new PresignDemoUploadCommandValidator().TestValidate(new PresignDemoUploadCommand(size)).IsValid);

	[Theory]
	[InlineData(-1, false)]
	[InlineData(UploadLimits.MaxBoardImageBytes, true)]
	[InlineData(UploadLimits.MaxBoardImageBytes + 1, false)]
	public void Should_cap_a_board_image(long size, bool valid) =>
		Assert.Equal(valid, new PresignBoardImageUploadCommandValidator().TestValidate(new PresignBoardImageUploadCommand(size)).IsValid);

	#endregion
}
