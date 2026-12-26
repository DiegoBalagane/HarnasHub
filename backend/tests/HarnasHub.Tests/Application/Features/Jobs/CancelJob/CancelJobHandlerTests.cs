#region Usings

using System.Text.Json;
using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.CancelJob;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.Results.AnalyzeUploadedDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Jobs.CancelJob;

public class CancelJobHandlerTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _dbContext = TestApplicationDbContext.Create();
	private readonly JobCancellations _cancellations = new();
	private readonly Guid _userId = Guid.NewGuid();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Should_signal_a_running_job()
	{
		var job = await AddAsync(BackgroundJobStatus.Running, _userId);

		var result = await HandleAsync(job.Id);

		Assert.False(result.IsError);
		Assert.True(_cancellations.Token(job.Id).IsCancellationRequested);
		Assert.Equal(BackgroundJobStatus.Running, job.Status);
	}

	[Fact]
	public async Task Should_close_a_queued_job_and_delete_its_upload()
	{
		var path = UploadedDemoFiles.NewTempPath();
		await File.WriteAllBytesAsync(path, [1]);
		var job = await AddAsync(
			BackgroundJobStatus.Queued, _userId, JsonSerializer.Serialize(new AnalyzeUploadedDemoCommand(path), JobJson.Options));

		await HandleAsync(job.Id);

		Assert.Equal((BackgroundJobStatus.Failed, JobOutcome.CancelledMessage), (job.Status, job.ErrorMessage));
		Assert.False(File.Exists(path));
	}

	[Fact]
	public async Task Should_not_stop_another_users_job()
	{
		var job = await AddAsync(BackgroundJobStatus.Running, Guid.NewGuid());

		var result = await HandleAsync(job.Id);

		Assert.Equal(JobErrors.Forbidden, result.FirstError);
		Assert.False(_cancellations.Token(job.Id).IsCancellationRequested);
	}

	[Fact]
	public async Task Should_report_a_missing_job()
	{
		var result = await HandleAsync(Guid.NewGuid());

		Assert.Equal(JobErrors.NotFound, result.FirstError);
	}

	#endregion

	#region Private Methods

	private Task<ErrorOr.ErrorOr<ErrorOr.Success>> HandleAsync(Guid jobId) =>
		new CancelJobHandler(_dbContext, new TestCurrentUserService(_userId), _cancellations, new TestRealtimeNotifier())
			.Handle(new CancelJobCommand(jobId), CancellationToken.None);

	private async Task<BackgroundJob> AddAsync(BackgroundJobStatus status, Guid userId, string payload = "{}")
	{
		var job = new BackgroundJob
		{
			Id = Guid.NewGuid(),
			Kind = JobKinds.AnalyzeUploadedDemo,
			Status = status,
			RequestedByUserId = userId,
			PayloadJson = payload,
			CreatedAtUtc = DateTime.UtcNow,
		};
		_dbContext.BackgroundJobs.Add(job);
		await _dbContext.SaveChangesAsync();
		return job;
	}

	#endregion
}
