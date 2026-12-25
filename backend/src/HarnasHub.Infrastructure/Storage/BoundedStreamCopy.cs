namespace HarnasHub.Infrastructure.Storage;

/// <summary>Stream copying that gives up once the source turns out larger than allowed, so a file cannot fill the disk.</summary>
public static class BoundedStreamCopy
{
	#region Public Fields

	/// <summary>Largest demo file (as uploaded or downloaded) the server reads.</summary>
	public const long MaxDemoBytes = 600L * 1024 * 1024;

	/// <summary>Largest demo after decompression.</summary>
	public const long MaxDecompressedDemoBytes = 1536L * 1024 * 1024;

	#endregion

	#region Public Methods

	/// <summary>Copies <paramref name="source"/> into <paramref name="destination"/>; throws <see cref="InvalidDataException"/> past <paramref name="maxBytes"/>.</summary>
	public static async Task CopyAsync(Stream source, Stream destination, long maxBytes, CancellationToken cancellationToken)
	{
		var buffer = new byte[81920];
		long total = 0;
		int read;
		while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
		{
			total += read;
			if (total > maxBytes)
			{
				throw new InvalidDataException($"Plik przekracza limit {maxBytes} bajtów.");
			}

			await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
		}
	}

	#endregion
}
