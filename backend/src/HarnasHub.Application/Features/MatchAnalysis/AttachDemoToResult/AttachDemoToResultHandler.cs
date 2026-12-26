#region Usings

using HarnasHub.Application.Features.Results.AnalyzeUploadedDemo;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Common.Notifications;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.Results.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.AttachDemoToResult;

/// <summary>Handles <see cref="AttachDemoToResultCommand"/>: buffers the uploaded demo to a temp file (the parser needs a
/// seekable stream), parses the full timeline, recognises "us" from the roster or the recorded score, stores the
/// timeline for the match and deletes the demo from storage whatever happens.</summary>
public class AttachDemoToResultHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IDemoParser demoParser,
	IRealtimeNotifier realtimeNotifier,
	TeamNotifications notifications,
	ILogger<AttachDemoToResultHandler> logger) : IRequestHandler<AttachDemoToResultCommand, ErrorOr<MatchDemoAnalysisDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<MatchDemoAnalysisDto>> Handle(AttachDemoToResultCommand request, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return ResultErrors.StorageNotConfigured;
		}

		var result = await dbContext.MatchResults.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.MatchResultId, cancellationToken);
		if (result is null)
		{
			await DeleteDemoAsync(request.ObjectKey);
			return ResultErrors.MatchNotFound;
		}

		DemoTimeline? timeline;
		try
		{
			timeline = await ParseAsync(request.ObjectKey, cancellationToken);
		}
		catch (UnsupportedDemoVersionException ex)
		{
			logger.LogWarning(ex, "Demka z nieobsługiwanej wersji CS2 (ObjectKey={ObjectKey})", request.ObjectKey);
			return DemoErrors.UnsupportedVersion;
		}

		if (timeline is null || timeline.Rounds.Count == 0)
		{
			return ResultErrors.InvalidDemoFile;
		}

		if (timeline.Stats is { IsIncomplete: true } && !request.AllowIncomplete)
		{
			return new MatchDemoAnalysisDto(result.Id, timeline.Rounds.Count, DemoTimelineSerializer.CurrentParserVersion, false)
			{
				NeedsConfirmation = true
			};
		}

		var roster = await MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken);
		var ourTeam = TimelineTeamResolver.ResolveOurTeam(timeline.Rounds, roster, result.OurScore, result.OpponentScore);

		var duplicateOf = await DuplicateMatchFinder.FindAsync(dbContext, fileStorage, timeline, cancellationToken, result.Id);

		try
		{
			var analysis = await MatchTimelineAttacher.AttachAsync(
				dbContext, fileStorage, result.Id, timeline, DemoTimelineSerializer.CurrentParserVersion, ourTeam, cancellationToken);

			var imported = 0;
			if (timeline.Stats is { } stats)
			{
				imported = await DemoStatSync.ApplyAsync(dbContext, result.Id, stats, ourTeam, cancellationToken);
				await dbContext.SaveChangesAsync(cancellationToken);
			}

			if (imported > 0)
			{
				await realtimeNotifier.NotifyAsync("stats", cancellationToken);
				await realtimeNotifier.NotifyAsync("dashboard", cancellationToken);
				await realtimeNotifier.NotifyAsync($"match-stats:{result.Id}", cancellationToken);
			}

			await realtimeNotifier.NotifyAsync($"match-analysis:{result.Id}", cancellationToken);
			// Re-attaching replaces the timeline, so the digest is posted again on purpose.
			await notifications.NotifyDemoReviewAsync(result.Id, cancellationToken);
			var score = timeline.Stats is null ? null : DemoScoreCalculator.Calculate(timeline.Stats.Rounds, ourTeam.ToHashSet());
			return new MatchDemoAnalysisDto(result.Id, analysis.RoundsCount, analysis.ParserVersion, ourTeam.Count > 0)
			{
				ImportedStats = imported,
				DemoOurScore = score?.OurScore,
				DemoOpponentScore = score?.OpponentScore,
				DemoMapName = timeline.MapName?.ToString(),
				DuplicateOf = duplicateOf
			};
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Nie udało się zapisać osi czasu meczu {MatchResultId}", result.Id);
			return MatchAnalysisErrors.TimelineSaveFailed;
		}
	}

	#endregion

	#region Private Methods

	private async Task<DemoTimeline?> ParseAsync(string objectKey, CancellationToken cancellationToken)
	{
		var tempFilePath = UploadedDemoFiles.NewTempPath();

		try
		{
			await using (var demoStream = await fileStorage.OpenReadAsync(objectKey, cancellationToken))
			await using (var tempFile = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
			{
				await demoStream.CopyToAsync(tempFile, cancellationToken);
			}

			await using var seekableStream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
			return await demoParser.ParseAsync(seekableStream, DemoParseOptions.MatchAnalysis, cancellationToken);
		}
		catch (Exception ex) when (ex is not UnsupportedDemoVersionException)
		{
			logger.LogWarning(ex, "Nie udało się odczytać demki dołączanej do meczu (ObjectKey={ObjectKey})", objectKey);
			return null;
		}
		finally
		{
			try
			{
				File.Delete(tempFilePath);
			}
			catch (Exception)
			{
				// Best-effort — a stray temp file in a recycled container is harmless.
			}

			await DeleteDemoAsync(objectKey);
		}
	}

	private async Task DeleteDemoAsync(string objectKey)
	{
		try
		{
			// Not tied to the request's token: a cancelled request must still not leave the demo behind in the bucket.
			await fileStorage.DeleteAsync(objectKey, CancellationToken.None);
		}
		catch (Exception)
		{
			// Best-effort — the bucket's lifecycle rule is the backstop for anything this misses.
		}
	}

	#endregion
}
