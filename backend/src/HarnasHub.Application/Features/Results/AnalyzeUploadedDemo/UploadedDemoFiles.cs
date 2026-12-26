#region Usings

using System.Text.RegularExpressions;
using ErrorOr;

#endregion

namespace HarnasHub.Application.Features.Results.AnalyzeUploadedDemo;

/// <summary>Naming of the temp files a direct demo upload is buffered into — the job payload only ever points at a file
/// of this exact shape in the temp directory, so a payload can never make the server read (and delete) anything else.</summary>
public static partial class UploadedDemoFiles
{
	#region Public Methods

	/// <summary>A fresh temp file path for one uploaded demo.</summary>
	public static string NewTempPath() => Path.Combine(Path.GetTempPath(), $"harnashub-demo-{Guid.NewGuid():N}.dem");

	/// <summary>Buffers <paramref name="source"/> to a temp file and passes it to <paramref name="start"/>, which takes the file
	/// over by succeeding. A broken upload, a cancellation or a rejected start leaves no file behind.</summary>
	public static async Task<ErrorOr<T>> HandOverAsync<T>(Stream source, Func<string, Task<ErrorOr<T>>> start, CancellationToken cancellationToken)
	{
		var path = NewTempPath();
		var handedOver = false;

		try
		{
			await using (var tempFile = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				await source.CopyToAsync(tempFile, cancellationToken);
			}

			var result = await start(path);
			handedOver = !result.IsError;
			return result;
		}
		finally
		{
			if (!handedOver)
			{
				TryDelete(path);
			}
		}
	}

	/// <summary>Whether <paramref name="path"/> is a path produced by <see cref="NewTempPath"/>.</summary>
	public static bool IsUploadTempPath(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}

		var directory = Path.GetDirectoryName(path);
		var tempDirectory = Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		return string.Equals(directory, tempDirectory, StringComparison.Ordinal) && TempFileName().IsMatch(Path.GetFileName(path));
	}

	/// <summary>Deletes the demo temp files a previous process left behind: those last written before
	/// <paramref name="writtenBeforeUtc"/>. Returns how many are gone.</summary>
	public static int DeleteLeftovers(DateTime writtenBeforeUtc, string? directory = null)
	{
		var deleted = 0;
		foreach (var path in Directory.EnumerateFiles(directory ?? Path.GetTempPath(), "harnashub-demo-*.dem"))
		{
			if (TempFileName().IsMatch(Path.GetFileName(path)) && File.GetLastWriteTimeUtc(path) < writtenBeforeUtc)
			{
				TryDelete(path);
				deleted += File.Exists(path) ? 0 : 1;
			}
		}

		return deleted;
	}

	/// <summary>Deletes the temp file, ignoring failures (a stray temp file in a recycled container is harmless).</summary>
	public static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception)
		{
			// Best-effort.
		}
	}

	#endregion

	#region Private Methods

	[GeneratedRegex("^harnashub-demo-[0-9a-f]{32}\\.dem$")]
	private static partial Regex TempFileName();

	#endregion
}
