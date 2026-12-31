using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Voice;

namespace HarnasHub.Tests.Infrastructure.Voice;

public class RecordingRulesTests
{
	#region Private Fields

	private static readonly DateTime Start = new(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc);

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(AccessLevel.Guest, false)]
	[InlineData(AccessLevel.Player, true)]
	[InlineData(AccessLevel.Manager, true)]
	public void Everybody_but_a_guest_may_use_the_commands(AccessLevel accessLevel, bool expected) =>
		Assert.Equal(expected, RecordingRules.MayCommand(new User { AccessLevel = accessLevel }));

	[Fact]
	public void Somebody_without_an_account_may_not_use_the_commands() => Assert.False(RecordingRules.MayCommand(null));

	[Theory]
	[InlineData(60.0, null, null)]
	[InlineData(60.0, 1.9, null)]
	[InlineData(60.0, 2.0, VoiceRecordingEndReason.ChannelEmpty)]
	[InlineData(299.9, null, null)]
	[InlineData(300.0, null, VoiceRecordingEndReason.TimeLimit)]
	public void Ends_after_two_empty_minutes_or_five_hours(double minutes, double? emptyMinutes, VoiceRecordingEndReason? expected) =>
		Assert.Equal(expected, RecordingRules.EndWithoutCommand(
			TimeSpan.FromMinutes(minutes), emptyMinutes is { } empty ? TimeSpan.FromMinutes(empty) : null));

	[Fact]
	public void Picks_the_nearest_game_inside_the_window()
	{
		var nearest = Event(EventType.Scrim, 1);
		Event[] events = [Event(EventType.Match, -3), nearest, Event(EventType.Training, 0)];

		Assert.Same(nearest, RecordingRules.PickEvent(events, Start));
	}

	[Theory]
	[InlineData(-4.0, true)]
	[InlineData(-4.1, false)]
	[InlineData(2.0, true)]
	[InlineData(2.1, false)]
	public void Looks_from_four_hours_before_to_two_hours_after(double hours, bool isPicked) =>
		Assert.Equal(isPicked, RecordingRules.PickEvent([Event(EventType.Match, hours)], Start) is not null);

	[Theory]
	[InlineData(4006, false, 0, "Rejoin")]
	[InlineData(4009, false, 0, "Rejoin")]
	[InlineData(null, false, 0, "Rejoin")]
	[InlineData(4014, false, 1, "Wait")]
	[InlineData(4014, false, 5, "Leave")]
	[InlineData(4014, true, 5, "Rejoin")]
	[InlineData(4022, false, 5, "Leave")]
	[InlineData(4017, false, 0, "Outdated")]
	public void Decides_by_the_close_code(int? code, bool serverChanged, int closedSeconds, string expected) =>
		Assert.Equal(expected, RecordingRules.AfterClose(code, serverChanged, TimeSpan.FromSeconds(closedSeconds)).ToString());

	[Theory]
	[InlineData(9, 1, true)]
	[InlineData(10, 1, false)]
	[InlineData(1, 0, false)]
	public void Resumes_only_a_fresh_recording_with_people_around(int minutes, int people, bool expected) =>
		Assert.Equal(expected, RecordingRules.CanResume(Start, Start.AddMinutes(minutes), people));

	[Theory]
	[InlineData(0, 0, false)]
	[InlineData(1000, 50, false)]
	[InlineData(1000, 51, true)]
	public void More_than_five_percent_lost_is_a_quality_issue(int packets, int lost, bool expected) =>
		Assert.Equal(expected, RecordingRules.IsLossy(packets, lost));

	[Theory]
	[InlineData(0, 49, false)]
	[InlineData(0, 50, true)]
	[InlineData(900, 100, false)]
	[InlineData(890, 110, true)]
	public void More_than_ten_percent_undecrypted_means_deaf(int received, int undecrypted, bool expected) =>
		Assert.Equal(expected, RecordingRules.IsDeaf(received, undecrypted));

	#endregion

	#region Private Methods

	private static Event Event(EventType type, double hours) =>
		new() { Id = Guid.NewGuid(), Title = "T", Type = type, StartsAtUtc = Start.AddHours(hours) };

	#endregion
}
