#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Calendar.GetEventAvailability;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.BackgroundServices;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

#endregion

namespace HarnasHub.Tests.Infrastructure.BackgroundServices;

/// <summary>The reminder about members who have not answered and have not read the game plan.</summary>
public class EventAnswerReminderTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestDiscordNotifier _discord = new();
	private readonly Guid _reader = Guid.NewGuid();

	#endregion

	#region Constructors

	public EventAnswerReminderTests()
	{
		_db.Users.Add(new User { Id = _reader, DiscordId = "1", DisplayName = "Reader", AccessLevel = AccessLevel.Player });
		_db.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "2", DisplayName = "Sleeper", AccessLevel = AccessLevel.Player });
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task Names_the_unanswered_and_those_who_have_not_read_the_plan_once()
	{
		var due = AddEvent("Due", createdHoursAgo: 2);
		AddEvent("Fresh", createdHoursAgo: 0);
		_db.EventGamePlans.Add(new EventGamePlan { Id = Guid.NewGuid(), EventId = due.Id, Notes = "Rush B" });
		_db.ReadReceipts.Add(new ReadReceipt { Id = Guid.NewGuid(), Kind = ReadReceiptKind.GamePlan, TargetId = due.Id, UserId = _reader });
		await _db.SaveChangesAsync();

		await RunOnceAsync(expectedMessages: 2);

		Assert.Equal(2, _discord.Messages.Count);
		Assert.All(_discord.Messages, message => Assert.DoesNotContain("Fresh", message));
		Assert.Contains("Reader", _discord.Messages[0]);
		Assert.Contains("Sleeper", _discord.Messages[0]);
		Assert.Contains("Sleeper", _discord.Messages[1]);
		Assert.DoesNotContain("Reader", _discord.Messages[1]);
		Assert.NotNull(_db.Events.Single(e => e.Id == due.Id).AnswerReminderSentAtUtc);

		await RunOnceAsync(expectedMessages: 3, timeoutMs: 300);
		Assert.Equal(2, _discord.Messages.Count);
	}

	[Fact]
	public async Task An_empty_plan_is_not_chased()
	{
		var due = AddEvent("Due", createdHoursAgo: 2);
		_db.EventGamePlans.Add(new EventGamePlan { Id = Guid.NewGuid(), EventId = due.Id, Notes = "" });
		await _db.SaveChangesAsync();

		await RunOnceAsync(expectedMessages: 2, timeoutMs: 500);

		Assert.Single(_discord.Messages);
	}

	#endregion

	#region Private Methods

	private Event AddEvent(string title, int createdHoursAgo)
	{
		var item = new Event
		{
			Id = Guid.NewGuid(),
			Title = title,
			StartsAtUtc = DateTime.UtcNow.AddHours(20),
			CreatedAtUtc = DateTime.UtcNow.AddHours(-createdHoursAgo)
		};
		_db.Events.Add(item);
		return item;
	}

	private async Task RunOnceAsync(int expectedMessages, int timeoutMs = 5000)
	{
		var services = new ServiceCollection();
		services.AddLogging();
		services.AddSingleton<IApplicationDbContext>(_db);
		services.AddSingleton<IDiscordNotifier>(_discord);
		services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<GetEventAvailabilityHandler>());
		await using var provider = services.BuildServiceProvider();
		var service = new EventReminderService(
			provider.GetRequiredService<IServiceScopeFactory>(),
			Options.Create(new ReminderSettings
			{
				CheckIntervalSeconds = 3600,
				LookaheadMinutes = 0,
				MatchBriefingHoursBefore = 0,
				MissingAnswersHoursBefore = 24
			}),
			NullLogger<EventReminderService>.Instance);

		await service.StartAsync(CancellationToken.None);
		var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		while (_discord.Messages.Count < expectedMessages && DateTime.UtcNow < deadline)
		{
			await Task.Delay(20);
		}

		// The sent flag is saved right after the last message.
		await Task.Delay(200);
		await service.StopAsync(CancellationToken.None);
	}

	#endregion
}
