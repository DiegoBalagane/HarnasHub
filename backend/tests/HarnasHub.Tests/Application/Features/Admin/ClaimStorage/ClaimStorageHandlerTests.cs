using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Admin.ClaimStorage;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Admin.ClaimStorage;

public class ClaimStorageHandlerTests
{
	[Fact]
	public async Task Should_report_an_owned_bucket()
	{
		var result = await Handle(StorageOwnershipState.Owned);

		Assert.Equal(StorageOwnershipState.Owned, result.Value.StorageOwnership);
	}

	[Theory]
	[InlineData(StorageOwnershipState.SharedBucket)]
	[InlineData(StorageOwnershipState.Unverified)]
	public async Task Should_fail_when_the_bucket_stays_blocked(StorageOwnershipState state)
	{
		var result = await Handle(state);

		Assert.True(result.IsError);
	}

	private static Task<ErrorOr.ErrorOr<ClaimStorageDto>> Handle(StorageOwnershipState state) =>
		new ClaimStorageHandler(new TestStorageOwnership(state)).Handle(new ClaimStorageCommand(), CancellationToken.None);
}
