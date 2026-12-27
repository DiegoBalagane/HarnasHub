#region Usings

using HarnasHub.Application.Common.Time;
using HarnasHub.Application.Features.Calendar.CreateEvent;
using HarnasHub.Application.Features.Calendar.DeleteEvent;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Calendar.Feed;

public class EventSeriesTests
{
	#region Private Fields

	// Monday 19 October 2026, 18:00 in Poland — the week before the clocks go back.
	private static readonly DateTime Start = new(2026, 10, 19, 16, 0, 0, DateTimeKind.Utc);

	#endregion

	#region Public Methods

	[Fact]
	public void Repeats_keep_the_local_hour_across_the_clock_change()
	{
		var starts = EventRecurrence.Starts(Start, [DayOfWeek.Monday, DayOfWeek.Wednesday], 2);

		Assert.Equal(4, starts.Count);
		Assert.All(starts, start => Assert.Equal(18, TeamTime.ToLocal(start).Hour));
		Assert.Equal(new DateTime(2026, 10, 26, 17, 0, 0), starts[2]);
	}

	[Fact]
	public void Without_repeat_days_there_is_one_start() =>
		Assert.Equal([Start], EventRecurrence.Starts(Start, [], 8));

	[Theory]
	[InlineData(0, false)]
	[InlineData(1, true)]
	[InlineData(16, true)]
	[InlineData(17, false)]
	public void Validator_limits_the_number_of_weeks(int weeks, bool valid)
	{
		var command = Command([DayOfWeek.Monday], weeks);

		Assert.Equal(valid, new CreateEventCommandValidator().Validate(command).IsValid);
	}

	[Fact]
	public void Validator_rejects_an_unknown_day() =>
		Assert.False(new CreateEventCommandValidator().Validate(Command([(DayOfWeek)9], 2)).IsValid);

	[Fact]
	public async Task Only_a_cycle_gets_a_series_id()
	{
		await using var db = TestApplicationDbContext.Create();

		var single = await Create(db, Command(null, 1));
		var cycle = await Create(db, Command([DayOfWeek.Monday], 3));

		Assert.False(single.IsInSeries);
		Assert.True(cycle.IsInSeries);
		Assert.Equal(4, db.Events.Count());
		Assert.Single(db.Events.Where(e => e.SeriesId != null).Select(e => e.SeriesId).Distinct().ToList());
		Assert.All(db.Events.ToList(), e => Assert.Equal(TimeSpan.FromHours(2), e.EndsAtUtc - e.StartsAtUtc));
	}

	[Theory]
	[InlineData(false, 2)]
	[InlineData(true, 1)]
	public async Task Deleting_removes_this_and_optionally_the_later_ones(bool includeFollowing, int left)
	{
		await using var db = TestApplicationDbContext.Create();
		await Create(db, Command([DayOfWeek.Monday], 3));
		var second = db.Events.OrderBy(e => e.StartsAtUtc).Skip(1).First();

		var result = await new DeleteEventHandler(db, new TestRealtimeNotifier(), new TestDiscordNotifier())
			.Handle(new DeleteEventCommand(second.Id, includeFollowing), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(left, db.Events.Count());
		Assert.DoesNotContain(db.Events, e => e.Id == second.Id);
	}

	#endregion

	#region Private Methods

	private static CreateEventCommand Command(List<DayOfWeek>? days, int weeks) =>
		new("T", EventType.Training, Start, Start.AddHours(2), null, null, null, null, days, weeks);

	private static async Task<EventDto> Create(TestApplicationDbContext db, CreateEventCommand command) =>
		(await new CreateEventHandler(db, new TestCurrentUserService(Guid.NewGuid()), new TestDiscordNotifier(), new TestRealtimeNotifier())
			.Handle(command, CancellationToken.None)).Value;

	#endregion
}
