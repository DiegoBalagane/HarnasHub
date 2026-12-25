#region Usings

using System.Collections.Concurrent;

#endregion

namespace HarnasHub.Application.Common.Jobs;

/// <summary>Lets a request stop a background job of this process: the worker runs each job under <see cref="Token"/>.</summary>
public sealed class JobCancellations
{
	#region Private Fields

	private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _sources = new();

	#endregion

	#region Public Methods

	/// <summary>The job's token, already cancelled when <see cref="Cancel"/> came first.</summary>
	public CancellationToken Token(Guid jobId) => Source(jobId).Token;

	/// <summary>Asks the job to stop.</summary>
	public void Cancel(Guid jobId) => Source(jobId).Cancel();

	/// <summary>Forgets a finished job.</summary>
	public void Release(Guid jobId) => _sources.TryRemove(jobId, out _);

	#endregion

	#region Private Methods

	private CancellationTokenSource Source(Guid jobId) => _sources.GetOrAdd(jobId, _ => new CancellationTokenSource());

	#endregion
}
