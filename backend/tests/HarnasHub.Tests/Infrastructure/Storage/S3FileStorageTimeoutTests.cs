using System.Net;
using System.Net.Sockets;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace HarnasHub.Tests.Infrastructure.Storage;

public class S3FileStorageTimeoutTests
{
	[Fact]
	public async Task Should_give_up_on_a_storage_that_never_answers()
	{
		// Accepts connections at the TCP level and then stays silent.
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		var port = ((IPEndPoint)listener.LocalEndpoint).Port;
		var storage = new S3FileStorage(
			Options.Create(new S3Settings { Endpoint = $"http://127.0.0.1:{port}", AccessKey = "a", SecretKey = "b", BucketName = "c" }),
			TimeSpan.FromMilliseconds(300));

		await Assert.ThrowsAsync<TimeoutException>(() => storage.OpenReadAsync("key", CancellationToken.None));

		listener.Stop();
	}
}
