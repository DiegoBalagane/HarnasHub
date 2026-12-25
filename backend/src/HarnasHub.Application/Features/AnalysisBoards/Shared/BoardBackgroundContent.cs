using HarnasHub.Application.Abstractions;

namespace HarnasHub.Application.Features.AnalysisBoards.Shared;

/// <summary>Checks that an uploaded board background really is an image: the browser writes straight to the bucket, so
/// its first bytes are the only proof of what arrived.</summary>
public static class BoardBackgroundContent
{
	#region Private Fields

	private const int HeaderLength = 12;

	#endregion

	#region Public Methods

	/// <summary>Whether the object behind <paramref name="objectKey"/> starts like a PNG, JPEG, GIF, WebP or BMP file;
	/// anything else is deleted, unless another board already shows it.</summary>
	public static async Task<bool> IsImageAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, Guid boardId, string objectKey, CancellationToken cancellationToken)
	{
		var header = new byte[HeaderLength];
		int read;

		await using (var content = await fileStorage.OpenReadAsync(objectKey, cancellationToken))
		{
			read = await content.ReadAtLeastAsync(header, HeaderLength, throwOnEndOfStream: false, cancellationToken);
		}

		if (HasImageSignature(header.AsSpan(0, read)))
		{
			return true;
		}

		await BoardBackgrounds.DeleteIfUnusedAsync(dbContext, fileStorage, boardId, objectKey, cancellationToken);
		return false;
	}

	#endregion

	#region Private Methods

	private static bool HasImageSignature(ReadOnlySpan<byte> header) =>
		header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
		|| header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])
		|| header.StartsWith("GIF87a"u8)
		|| header.StartsWith("GIF89a"u8)
		|| header.StartsWith("BM"u8)
		|| (header.Length >= HeaderLength && header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8));

	#endregion
}
