using HarnasHub.Infrastructure.Storage;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Storage;

public class BoundedStreamCopyTests
{
	#region Public Methods

	[Fact]
	public async Task Should_copy_a_source_of_exactly_the_limit()
	{
		var destination = new MemoryStream();

		await BoundedStreamCopy.CopyAsync(new MemoryStream(new byte[200_000]), destination, 200_000, CancellationToken.None);

		Assert.Equal(200_000, destination.Length);
	}

	[Fact]
	public async Task Should_give_up_one_byte_past_the_limit()
	{
		var destination = new MemoryStream();

		await Assert.ThrowsAsync<InvalidDataException>(() =>
			BoundedStreamCopy.CopyAsync(new MemoryStream(new byte[200_001]), destination, 200_000, CancellationToken.None));

		Assert.True(destination.Length <= 200_000);
	}

	#endregion
}
