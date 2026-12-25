using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Application.Features.OpponentManagement.Shared;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HarnasHub.Application.Features.OpponentManagement.DeleteOpponent;

/// <summary>Handles <see cref="DeleteOpponentCommand"/>: results and events are removed with the same rules as their own delete
/// commands (<see cref="ResultRemoval"/>, <see cref="EventRemoval"/>), scouting-only data directly and its S3 timelines best-effort.</summary>
public class DeleteOpponentHandler(
	IApplicationDbContext dbContext,
	IDiscordNotifier discordNotifier,
	ICurrentUserService currentUser,
	IFileStorage fileStorage,
	IRealtimeNotifier realtimeNotifier,
	ILogger<DeleteOpponentHandler> logger) : IRequestHandler<DeleteOpponentCommand, ErrorOr<DeleteOpponentResultDto>>
{
	#region Public Methods

	public async Task<ErrorOr<DeleteOpponentResultDto>> Handle(DeleteOpponentCommand request, CancellationToken cancellationToken)
	{
		var key = OpponentNames.ToKey(request.Name);

		var matches = await dbContext.MatchResults
			.Where(m => m.Opponent.Trim().ToLower() == key).ToListAsync(cancellationToken);
		var events = await dbContext.Events
			.Where(e => e.Opponent != null && e.Opponent.Trim().ToLower() == key).ToListAsync(cancellationToken);

		var notes = await dbContext.OpponentNotes.Where(n => n.OpponentName.Trim().ToLower() == key).ToListAsync(cancellationToken);
		var links = await dbContext.OpponentFaceitLinks.Where(l => l.OpponentKey == key).ToListAsync(cancellationToken);
		var snapshots = await dbContext.OpponentReportSnapshots.Where(s => s.OpponentKey == key).ToListAsync(cancellationToken);
		var analyses = await dbContext.OpponentDemoAnalyses.Where(a => a.OpponentKey == key).ToListAsync(cancellationToken);
		var hidden = await dbContext.HiddenOpponents.Where(h => h.OpponentKey == key).ToListAsync(cancellationToken);

		if (notes.Count + links.Count + snapshots.Count + analyses.Count + hidden.Count + matches.Count + events.Count == 0)
		{
			return OpponentManagementErrors.NotFound;
		}

		List<MatchDemoAnalysis> matchAnalyses = [];
		if (request.IncludeHistory)
		{
			// Staged together with the scouting data below, so the whole deletion is one SaveChanges.
			matchAnalyses = await ResultRemoval.StageAsync(dbContext, matches, cancellationToken);
			await EventRemoval.StageAsync(dbContext, events, cancellationToken);
		}

		// Results/events that stay would bring the name back into the list, so the opponent is hidden instead.
		var historyRemains = !request.IncludeHistory && (matches.Count > 0 || events.Count > 0);

		dbContext.OpponentNotes.RemoveRange(notes);
		dbContext.OpponentFaceitLinks.RemoveRange(links);
		dbContext.OpponentReportSnapshots.RemoveRange(snapshots);
		dbContext.OpponentDemoAnalyses.RemoveRange(analyses);

		if (!historyRemains)
		{
			dbContext.HiddenOpponents.RemoveRange(hidden);
		}
		else if (hidden.Count == 0)
		{
			dbContext.HiddenOpponents.Add(new HiddenOpponent
			{
				Id = Guid.NewGuid(),
				OpponentKey = key,
				DisplayName = request.Name.Trim(),
				HiddenAtUtc = DateTime.UtcNow,
				HiddenByUserId = currentUser.UserId
			});
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		await DeleteTimelinesAsync(analyses, cancellationToken);
		await DeleteStoredSummaryAsync(key, cancellationToken);
		if (request.IncludeHistory)
		{
			await AnnounceHistoryRemovalAsync(matches, matchAnalyses, events, cancellationToken);
		}

		await realtimeNotifier.NotifyAsync("opponents", cancellationToken);

		return new DeleteOpponentResultDto(
			notes.Count, analyses.Count, request.IncludeHistory ? matches.Count : 0, request.IncludeHistory ? events.Count : 0, historyRemains);
	}

	#endregion

	#region Private Methods

	/// <summary>Does once, after the save, what the single-item delete commands do per item: files, Discord notices of
	/// deleted matches and one refresh per affected topic.</summary>
	private async Task AnnounceHistoryRemovalAsync(
		List<MatchResult> matches, List<MatchDemoAnalysis> matchAnalyses, List<Event> events, CancellationToken cancellationToken)
	{
		await ResultRemoval.DeleteFilesAsync(fileStorage, matchAnalyses);
		foreach (var calendarEvent in events.Where(e => e.Type == EventType.Match))
		{
			await discordNotifier.SendAsync(DiscordChannel.MatchSchedule, MatchEventFormatter.Deleted(calendarEvent), cancellationToken);
		}

		string?[] topics = [matches.Count > 0 ? "results" : null, matches.Count > 0 ? "stats" : null, events.Count > 0 ? "calendar" : null];
		foreach (var topic in topics.OfType<string>())
		{
			await realtimeNotifier.NotifyAsync(topic, cancellationToken);
		}

		if (matches.Count + events.Count > 0)
		{
			await realtimeNotifier.NotifyAsync("dashboard", cancellationToken);
		}
	}

	/// <summary>Removes the old stored summary (absent is fine); a failure is logged and never fails the delete.</summary>
	private async Task DeleteStoredSummaryAsync(string opponentKey, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return;
		}

		try
		{
			await fileStorage.DeleteAsync(StorageKeys.RetiredOpponentSummary(opponentKey), cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Nie udało się usunąć zapisanego podsumowania przeciwnika");
		}
	}

	/// <summary>Removes the S3 timelines of the deleted analyses; a failure is logged and never fails the delete (an orphaned object is harmless).</summary>
	private async Task DeleteTimelinesAsync(List<OpponentDemoAnalysis> analyses, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return;
		}

		foreach (var analysis in analyses)
		{
			try
			{
				await fileStorage.DeleteAsync(analysis.TimelineObjectKey, cancellationToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				logger.LogWarning(ex, "Nie udało się usunąć osi czasu demki przeciwnika (ObjectKey={ObjectKey})", analysis.TimelineObjectKey);
			}
		}
	}

	#endregion
}
