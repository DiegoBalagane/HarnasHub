namespace HarnasHub.Application.Common;

/// <summary>Largest files a browser may upload.</summary>
public static class UploadLimits
{
	/// <summary>Same cap the server applies when it reads a demo back.</summary>
	public const long MaxDemoBytes = 600L * 1024 * 1024;

	/// <summary>Analysis board background screenshot.</summary>
	public const long MaxBoardImageBytes = 10L * 1024 * 1024;

	/// <summary>Compressed grenade video (30 s of 1080p at 6 Mb/s is about 23 MB).</summary>
	public const long MaxNadeVideoBytes = 32L * 1024 * 1024;

	/// <summary>Poster frame of a grenade video.</summary>
	public const long MaxNadePosterBytes = 200L * 1024;

	/// <summary>Whole multipart request carrying a video and its poster.</summary>
	public const long MaxNadeUploadRequestBytes = 33L * 1024 * 1024;
}
