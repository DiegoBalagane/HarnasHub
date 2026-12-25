namespace HarnasHub.Application.Common;

/// <summary>Largest files a browser may upload straight to object storage.</summary>
public static class UploadLimits
{
	/// <summary>Same cap the server applies when it reads a demo back.</summary>
	public const long MaxDemoBytes = 600L * 1024 * 1024;

	/// <summary>Analysis board background screenshot.</summary>
	public const long MaxBoardImageBytes = 10L * 1024 * 1024;
}
