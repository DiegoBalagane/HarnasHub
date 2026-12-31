#region Usings

using System.Text.RegularExpressions;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.BackgroundServices;

/// <summary>Hourly sweep of objects nobody claimed: parked timelines older than <see cref="MatchTimelineStorage.PendingRetention"/>,
/// uploaded demos no job is waiting for, board backgrounds no board uses and grenade videos no entry uses, older than
/// <see cref="UploadRetention"/>. Also removes voice recordings whose time is up.</summary>
public partial class StorageCleanupService(
	IFileStorage fileStorage,
	IStorageOwnership ownership,
	IServiceScopeFactory scopeFactory,
	IOptions<VoiceRecordingSettings> voiceSettings,
	ILogger<StorageCleanupService> logger)
	: BackgroundService
{
	#region Public Fields

	/// <summary>How long an uploaded demo or board background may stay unclaimed.</summary>
	public static readonly TimeSpan UploadRetention = TimeSpan.FromHours(24);

	#endregion

	#region Private Fields

	private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

	#endregion

	#region Public Methods

	/// <summary>Runs one sweep, unless the bucket is not provably this environment's own; a failure of one kind does not
	/// stop the others.</summary>
	public async Task SweepAsync(DateTime nowUtc, CancellationToken cancellationToken)
	{
		var state = await ownership.CheckAsync(cancellationToken);
		if (state != StorageOwnershipState.Owned)
		{
			logger.LogWarning("Sprzątanie magazynu plików wstrzymane, niczego nie usunięto: {Reason}", state.Describe());
			return;
		}

		await RunAsync("tymczasowych osi czasu meczów", () => fileStorage.DeleteOlderThanAsync(
			MatchTimelineStorage.PendingPrefix, nowUtc - MatchTimelineStorage.PendingRetention, cancellationToken));

		await RunAsync("porzuconych demek", async () => await fileStorage.DeleteOlderThanAsync(
			$"{StorageKeys.DemoPrefix}/", nowUtc - UploadRetention, cancellationToken, await DemosAwaitedByJobsAsync(cancellationToken)));

		await RunAsync("nieużywanych teł tablic", async () => await fileStorage.DeleteOlderThanAsync(
			$"{StorageKeys.BoardImagePrefix}/", nowUtc - UploadRetention, cancellationToken, await UsedBoardImagesAsync(cancellationToken)));

		await RunAsync("nieużywanych filmów granatów", async () => await fileStorage.DeleteOlderThanAsync(
			$"{StorageKeys.NadeVideoPrefix}/", nowUtc - UploadRetention, cancellationToken, await UsedNadeVideosAsync(cancellationToken)));

		await RunAsync("starych nagrań głosu", () => DeleteOldRecordingsAsync(
			nowUtc - TimeSpan.FromDays(Math.Max(1, voiceSettings.Value.RetentionDays)), cancellationToken));
	}

	#endregion

	#region Protected Methods

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return;
		}

		while (!stoppingToken.IsCancellationRequested)
		{
			await SweepAsync(DateTime.UtcNow, stoppingToken);
			await Task.Delay(Interval, stoppingToken);
		}
	}

	#endregion

	#region Private Methods

	private async Task RunAsync(string what, Func<Task<int>> sweep)
	{
		try
		{
			var deleted = await sweep();
			if (deleted > 0)
			{
				logger.LogInformation("Usunięto {Count} {What}", deleted, what);
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Błąd podczas czyszczenia {What}", what);
		}
	}

	/// <summary>Removes recordings that ended before <paramref name="endedBeforeUtc"/> and nobody chose to keep: the files
	/// first, so that a failure leaves the row for the next sweep.</summary>
	private async Task<int> DeleteOldRecordingsAsync(DateTime endedBeforeUtc, CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		var recordings = await dbContext.VoiceRecordings
			.Where(r => !r.KeepForever && (r.EndedAtUtc ?? r.LastSegmentAtUtc ?? r.StartedAtUtc) < endedBeforeUtc)
			.ToListAsync(cancellationToken);
		var deleted = 0;

		foreach (var recording in recordings)
		{
			try
			{
				await VoiceFiles.DeletePrefixAsync(fileStorage, StorageKeys.VoiceRecordingPrefix(recording.Id), cancellationToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				logger.LogWarning(ex, "Nie udało się usunąć plików nagrania {RecordingId}", recording.Id);
				continue;
			}

			dbContext.VoiceTracks.RemoveRange(
				await dbContext.VoiceTracks.Where(track => track.RecordingId == recording.Id).ToListAsync(cancellationToken));
			dbContext.VoiceRecordings.Remove(recording);
			await dbContext.SaveChangesAsync(cancellationToken);
			deleted++;
		}

		return deleted;
	}

	private async Task<HashSet<string>> DemosAwaitedByJobsAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		var payloads = await dbContext.BackgroundJobs
			.Where(job => job.Status == BackgroundJobStatus.Queued || job.Status == BackgroundJobStatus.Running)
			.Select(job => job.PayloadJson)
			.ToListAsync(cancellationToken);

		return payloads.SelectMany(payload => DemoKeyInPayload().Matches(payload).Select(match => match.Value)).ToHashSet();
	}

	private async Task<HashSet<string>> UsedBoardImagesAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		var keys = await dbContext.AnalysisBoards
			.Where(board => board.BackgroundImageObjectKey != null)
			.Select(board => board.BackgroundImageObjectKey!)
			.ToListAsync(cancellationToken);

		return keys.ToHashSet();
	}

	private async Task<HashSet<string>> UsedNadeVideosAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
		var ids = await dbContext.NadeEntries
			.Where(nade => nade.VideoId != null)
			.Select(nade => nade.VideoId!.Value)
			.ToListAsync(cancellationToken);

		return ids.SelectMany(id => new[] { StorageKeys.NadeVideo(id), StorageKeys.NadePoster(id) }).ToHashSet();
	}

	[GeneratedRegex("demos/[0-9a-f]{32}")]
	private static partial Regex DemoKeyInPayload();

	#endregion
}
