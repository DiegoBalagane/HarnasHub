#region Usings

using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Demos;
using HarnasHub.Infrastructure.Jobs;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Tests.Infrastructure.Demos;

public class DemoParseLimiterTests
{
	#region Public Methods

	[Fact]
	public async Task Parses_wait_for_a_slot_which_is_freed_on_failure_and_cancellation()
	{
		var limiter = new DemoParseLimiter(Options.Create(new BackgroundJobOptions { DemoConcurrency = 1 }));
		var gate = new TaskCompletionSource<int>();
		var first = limiter.RunAsync(() => gate.Task, CancellationToken.None);
		using var cancellation = new CancellationTokenSource();
		var cancelled = limiter.RunAsync(() => Task.FromResult(2), cancellation.Token);
		var third = limiter.RunAsync(() => Task.FromResult(3), CancellationToken.None);

		Assert.False(third.IsCompleted);
		await cancellation.CancelAsync();
		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
		gate.SetException(new InvalidDataException());

		await Assert.ThrowsAsync<InvalidDataException>(() => first);
		Assert.Equal(3, await third.WaitAsync(TimeSpan.FromSeconds(5)));
	}

	[Fact]
	public void Pro_demos_run_one_at_a_time_on_their_own_lane()
	{
		var settings = new BackgroundJobOptions { DemoConcurrency = 3 };

		Assert.Equal(1, BackgroundJobWorker.LaneConcurrency(JobLane.ProDemo, settings));
		Assert.Equal(3, BackgroundJobWorker.LaneConcurrency(JobLane.Demo, settings));
		Assert.Equal(JobLane.ProDemo, JobRegistry.ByKind(JobKinds.AnalyzeTrainingDemo)!.Lane);
		Assert.Equal(JobLane.Demo, JobRegistry.ByKind(JobKinds.TrainRoundModel)!.Lane);
	}

	#endregion
}
