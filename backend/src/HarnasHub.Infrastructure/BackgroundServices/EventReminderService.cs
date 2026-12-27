using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using HarnasHub.Application.Features.Availability.Shared;
using HarnasHub.Application.Features.Calendar.GetEventAvailability;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HarnasHub.Infrastructure.BackgroundServices;

/// <summary>
/// Periodically checks for events starting within <see cref="ReminderSettings.LookaheadMinutes"/> that haven't
/// had a reminder sent yet, and posts one to Discord. Each event is reminded exactly once (`ReminderSentAtUtc`).
/// </summary>
public class EventReminderService(
	IServiceScopeFactory scopeFactory,
	IOptions<ReminderSettings> settings,
	ILogger<EventReminderService> logger) : BackgroundService
{
	#region Protected Methods

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		var interval = TimeSpan.FromSeconds(Math.Max(5, settings.Value.CheckIntervalSeconds));

		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				await SendDueRemindersAsync(stoppingToken);
				await SendMatchBriefingsAsync(stoppingToken);
				await SendMissingAnswerRemindersAsync(stoppingToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				logger.LogError(ex, "Błąd podczas sprawdzania przypomnień o wydarzeniach");
			}

			await Task.Delay(interval, stoppingToken);
		}
	}

	#endregion

	#region Private Methods

	private async Task SendDueRemindersAsync(CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<Application.Abstractions.IApplicationDbContext>();
		var discordNotifier = scope.ServiceProvider.GetRequiredService<IDiscordNotifier>();

		var now = DateTime.UtcNow;
		var lookahead = now.AddMinutes(settings.Value.LookaheadMinutes);

		var dueEvents = await dbContext.Events
			.Where(e => e.ReminderSentAtUtc == null && e.StartsAtUtc > now && e.StartsAtUtc <= lookahead)
			.ToListAsync(cancellationToken);

		foreach (var calendarEvent in dueEvents)
		{
			var minutesUntil = (int)(calendarEvent.StartsAtUtc - now).TotalMinutes;

			await discordNotifier.SendAsync(
				MatchEventFormatter.ChannelFor(calendarEvent.Type),
				MatchEventFormatter.Reminder(calendarEvent, minutesUntil),
				cancellationToken);

			calendarEvent.ReminderSentAtUtc = now;
		}

		if (dueEvents.Count > 0)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
	}


	/// <summary>Posts the opponent-report briefing for matches starting within <see cref="ReminderSettings.MatchBriefingHoursBefore"/>
	/// hours, once per event (<c>BriefingSentAtUtc</c>); events whose opponent has no report yet are left to retry later.</summary>
	private async Task SendMatchBriefingsAsync(CancellationToken cancellationToken)
	{
		var hours = settings.Value.MatchBriefingHoursBefore;
		if (hours <= 0)
		{
			return;
		}

		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<Application.Abstractions.IApplicationDbContext>();
		var discordNotifier = scope.ServiceProvider.GetRequiredService<IDiscordNotifier>();

		var now = DateTime.UtcNow;
		var horizon = now.AddHours(hours);

		var dueEvents = await dbContext.Events
			.Where(e => e.Type == EventType.Match && e.Opponent != null && e.BriefingSentAtUtc == null
				&& e.StartsAtUtc > now && e.StartsAtUtc <= horizon)
			.ToListAsync(cancellationToken);

		var sent = false;
		foreach (var calendarEvent in dueEvents)
		{
			var opponent = calendarEvent.Opponent!.Trim();
			if (opponent.Length == 0)
			{
				continue;
			}

			var report = await OpponentReportSnapshots.LoadAsync(dbContext, OpponentNames.ToKey(opponent), cancellationToken);
			if (report is null)
			{
				continue;
			}

			var url = scope.ServiceProvider.GetRequiredService<IFrontendLinks>().OpponentReport(opponent);

			await discordNotifier.SendAsync(DiscordChannel.OpponentScouting, MatchBriefingFormatter.Format(calendarEvent.Title, opponent, report, url), cancellationToken);
			calendarEvent.BriefingSentAtUtc = now;
			sent = true;
		}

		if (sent)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
	}

	/// <summary>Names on Discord the members without an answer to an event starting within
	/// <see cref="ReminderSettings.MissingAnswersHoursBefore"/> hours, and those who have not confirmed its game plan,
	/// once per event (<c>AnswerReminderSentAtUtc</c>).</summary>
	private async Task SendMissingAnswerRemindersAsync(CancellationToken cancellationToken)
	{
		var hours = settings.Value.MissingAnswersHoursBefore;
		if (hours <= 0)
		{
			return;
		}

		using var scope = scopeFactory.CreateScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<Application.Abstractions.IApplicationDbContext>();
		var discordNotifier = scope.ServiceProvider.GetRequiredService<IDiscordNotifier>();
		var sender = scope.ServiceProvider.GetRequiredService<ISender>();

		var now = DateTime.UtcNow;
		var horizon = now.AddHours(hours);
		// A just created event has had its own announcement, so it waits an hour before anyone is chased.
		var createdBefore = now.AddHours(-1);

		var dueEvents = await dbContext.Events
			.Where(e => e.AnswerReminderSentAtUtc == null && e.StartsAtUtc > now && e.StartsAtUtc <= horizon
				&& e.CreatedAtUtc <= createdBefore)
			.ToListAsync(cancellationToken);

		foreach (var calendarEvent in dueEvents)
		{
			var answers = await sender.Send(new GetEventAvailabilityQuery(calendarEvent.Id), cancellationToken);
			if (answers.IsError)
			{
				continue;
			}

			var missing = answers.Value
				.Where(member => member.Status == EffectiveAvailabilityCalculator.NotSetStatus)
				.Select(member => member.InGameNickname ?? member.DisplayName)
				.ToList();

			if (missing.Count > 0)
			{
				await discordNotifier.SendAsync(
					MatchEventFormatter.ChannelFor(calendarEvent.Type),
					MatchEventFormatter.MissingAnswers(calendarEvent, missing),
					cancellationToken);
			}

			var unread = await UnreadPlanNamesAsync(dbContext, calendarEvent.Id, cancellationToken);
			if (unread.Count > 0)
			{
				await discordNotifier.SendAsync(
					MatchEventFormatter.ChannelFor(calendarEvent.Type),
					MatchEventFormatter.UnreadPlan(calendarEvent, unread),
					cancellationToken);
			}

			calendarEvent.AnswerReminderSentAtUtc = now;
		}

		if (dueEvents.Count > 0)
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
	}

	/// <summary>Squad members without a read receipt for the event's plan; empty when there is no plan to read.</summary>
	private static async Task<List<string>> UnreadPlanNamesAsync(
		Application.Abstractions.IApplicationDbContext dbContext, Guid eventId, CancellationToken cancellationToken)
	{
		var hasPlan = await dbContext.EventGamePlans.AnyAsync(p => p.EventId == eventId && p.Notes != null && p.Notes != "", cancellationToken)
			|| await dbContext.EventGamePlanItems.AnyAsync(i => i.EventId == eventId, cancellationToken);
		if (!hasPlan)
		{
			return [];
		}

		var readers = await dbContext.ReadReceipts
			.Where(r => r.Kind == ReadReceiptKind.GamePlan && r.TargetId == eventId)
			.Select(r => r.UserId)
			.ToListAsync(cancellationToken);

		return await dbContext.Users.AsNoTracking()
			.WherePlaysInSquad()
			.Where(u => !readers.Contains(u.Id))
			.OrderBy(u => u.DisplayName)
			.Select(u => u.InGameNickname ?? u.DisplayName)
			.ToListAsync(cancellationToken);
	}

	#endregion
}
