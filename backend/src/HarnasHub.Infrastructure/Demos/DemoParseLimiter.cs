#region Usings

using HarnasHub.Core.Options;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Demos;

/// <summary>Caps the demos parsed at once across all job lanes (parsing is memory-heavy). One per process.</summary>
public sealed class DemoParseLimiter(IOptions<BackgroundJobOptions> options)
{
	#region Private Fields

	private const int MaxParses = 4;
	private readonly SemaphoreSlim _slots = new(Math.Clamp(options.Value.DemoConcurrency, 1, MaxParses));

	#endregion

	#region Public Methods

	/// <summary>Waits for a free slot, runs <paramref name="parse"/> and frees the slot however it ends.</summary>
	public async Task<T> RunAsync<T>(Func<Task<T>> parse, CancellationToken cancellationToken)
	{
		await _slots.WaitAsync(cancellationToken);
		try
		{
			return await parse();
		}
		finally
		{
			_slots.Release();
		}
	}

	#endregion
}
