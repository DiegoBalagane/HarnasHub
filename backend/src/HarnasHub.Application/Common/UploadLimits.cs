namespace HarnasHub.Application.Common;

/// <summary>Largest files a browser may upload.</summary>
public static class UploadLimits
{
	/// <summary>Same cap the server applies when it reads a demo back.</summary>
	public const long MaxDemoBytes = 600L * 1024 * 1024;

	/// <summary>Analysis board background screenshot.</summary>
	public const long MaxBoardImageBytes = 10L * 1024 * 1024;

	/// <summary>Compressed grenade video (30 s at 2 Mb/s is about 7.5 MB).</summary>
	public const long MaxNadeVideoBytes = 10L * 1024 * 1024;

	/// <summary>Poster frame of a grenade video.</summary>
	public const long MaxNadePosterBytes = 200L * 1024;

	/// <summary>Whole multipart request carrying a video and its poster.</summary>
	public const long MaxNadeUploadRequestBytes = 11L * 1024 * 1024;
}
