using ErrorOr;
using HarnasHub.Application.Features.Results.AnalyzeUploadedDemo;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Results.AnalyzeUploadedDemo;

public class UploadedDemoHandOverTests
{
	#region Public Methods

	[Fact]
	public void Leftovers_of_a_previous_process_are_deleted_and_nothing_else()
	{
		var directory = Directory.CreateTempSubdirectory("demo-leftovers-").FullName;
		var started = DateTime.UtcNow;
		var old = Create(directory, $"harnashub-demo-{Guid.NewGuid():N}.dem", started.AddHours(-1));
		var current = Create(directory, $"harnashub-demo-{Guid.NewGuid():N}.dem", started.AddMinutes(1));
		var foreign = Create(directory, "match.dem", started.AddHours(-1));

		var deleted = UploadedDemoFiles.DeleteLeftovers(started, directory);

		Assert.Equal(1, deleted);
		Assert.False(File.Exists(old));
		Assert.True(File.Exists(current));
		Assert.True(File.Exists(foreign));
		Directory.Delete(directory, recursive: true);
	}

	private static string Create(string directory, string name, DateTime writtenUtc)
	{
		var path = Path.Combine(directory, name);
		File.WriteAllBytes(path, [1]);
		File.SetLastWriteTimeUtc(path, writtenUtc);
		return path;
	}

	[Fact]
	public async Task A_cancelled_upload_leaves_no_file()
	{
		var source = new BrokenStream();

		await Assert.ThrowsAsync<OperationCanceledException>(() => UploadedDemoFiles.HandOverAsync<Success>(
			source, _ => throw new InvalidOperationException("never reached"), CancellationToken.None));

		// The very file of this upload: other tests add and remove demo files in the same temp directory.
		Assert.True(UploadedDemoFiles.IsUploadTempPath(source.WrittenTo));
		Assert.False(File.Exists(source.WrittenTo));
	}

	[Fact]
	public async Task A_rejected_or_failed_start_leaves_no_file()
	{
		var paths = new List<string>();

		var rejected = await UploadedDemoFiles.HandOverAsync<Success>(
			new MemoryStream([1, 2]), path => { paths.Add(path); return Task.FromResult<ErrorOr<Success>>(Error.Validation()); }, CancellationToken.None);
		await Assert.ThrowsAsync<InvalidOperationException>(() => UploadedDemoFiles.HandOverAsync<Success>(
			new MemoryStream([1]), path => { paths.Add(path); throw new InvalidOperationException(); }, CancellationToken.None));

		Assert.True(rejected.IsError);
		Assert.Equal(2, paths.Count);
		Assert.All(paths, path => Assert.False(File.Exists(path)));
	}

	[Fact]
	public async Task A_started_job_keeps_the_file()
	{
		var kept = "";

		await UploadedDemoFiles.HandOverAsync<Success>(
			new MemoryStream([1, 2, 3]), path => { kept = path; return Task.FromResult<ErrorOr<Success>>(Result.Success); }, CancellationToken.None);

		Assert.Equal(3, new FileInfo(kept).Length);
		File.Delete(kept);
	}

	#endregion

	/// <summary>Delivers a few bytes and then fails like a dropped upload.</summary>
	private sealed class BrokenStream : MemoryStream
	{
		public string? WrittenTo { get; private set; }

		public override async Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
		{
			WrittenTo = ((FileStream)destination).Name;
			await destination.WriteAsync(new byte[7919], cancellationToken);
			throw new OperationCanceledException();
		}
	}
}
