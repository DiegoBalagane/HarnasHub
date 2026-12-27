#region Usings

using HarnasHub.Application.Common.Notifications;
using HarnasHub.Application.Common.Time;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.Calendar.Shared;

/// <summary>Pure Polish texts and routing for calendar notifications: match events go to the match schedule channel, everything else to announcements.</summary>
public static class MatchEventFormatter
{
	#region Public Methods

	/// <summary>The channel an event's notifications (create message, reminder) belong to.</summary>
	public static DiscordChannel ChannelFor(EventType type) =>
		type == EventType.Match ? DiscordChannel.MatchSchedule : DiscordChannel.Announcements;

	/// <summary>The Polish label of an event type, e.g. "Mecz".</summary>
	public static string TypeLabel(EventType type) => type switch
	{
		EventType.Training => "Trening",
		EventType.PickupGame => "Gra luźna",
		EventType.Match => "Mecz",
		EventType.Tournament => "Turniej",
		EventType.Scrim => "Sparing",
		_ => type.ToString()
	};

	/// <summary>Text for a freshly created event of any type; a series is announced once, with its length.</summary>
	public static string Created(Event calendarEvent, int occurrences = 1) =>
		$"📅 Nowe wydarzenie: **{DiscordMessage.Escape(calendarEvent.Title)}** ({TypeLabel(calendarEvent.Type)}){OpponentPart(calendarEvent)} — {When(calendarEvent)}"
			+ (occurrences > 1 ? $" (co tydzień, terminów: {occurrences})" : "");

	/// <summary>Text for an edited match event.</summary>
	public static string Updated(Event calendarEvent) =>
		$"✏️ Zmiana w meczu: **{DiscordMessage.Escape(calendarEvent.Title)}**{OpponentPart(calendarEvent)} — {When(calendarEvent)}{LocationPart(calendarEvent)}";

	/// <summary>Text for a deleted match event.</summary>
	public static string Deleted(Event calendarEvent, int count = 1) =>
		$"🗑️ Usunięto mecz z kalendarza: **{DiscordMessage.Escape(calendarEvent.Title)}**{OpponentPart(calendarEvent)} — {When(calendarEvent)}"
			+ (count > 1 ? $" i kolejne z cyklu (razem {count})" : "");

	/// <summary>Reminder text: "⏰ … zaczyna się za N min".</summary>
	public static string Reminder(Event calendarEvent, int minutesUntil) =>
		$"⏰ **{DiscordMessage.Escape(calendarEvent.Title)}** zaczyna się za {minutesUntil} min{LocationPart(calendarEvent)}";

	/// <summary>Names the members who have not said whether they will play.</summary>
	public static string MissingAnswers(Event calendarEvent, IEnumerable<string> names) =>
		$"❓ Brak odpowiedzi na **{DiscordMessage.Escape(calendarEvent.Title)}** ({When(calendarEvent)}): "
			+ string.Join(", ", names.Select(DiscordMessage.Escape));

	/// <summary>Names the members who have not confirmed reading the event's game plan.</summary>
	public static string UnreadPlan(Event calendarEvent, IEnumerable<string> names) =>
		$"📋 Plan na **{DiscordMessage.Escape(calendarEvent.Title)}** ({When(calendarEvent)}) — nie potwierdzili: "
			+ string.Join(", ", names.Select(DiscordMessage.Escape));

	/// <summary>True when an edit touched type, title, time, place or opponent — notes/link-only edits stay silent.</summary>
	public static bool IsSignificantChange(Event before, Event after) =>
		before.Type != after.Type
		|| before.Title != after.Title
		|| before.StartsAtUtc != after.StartsAtUtc
		|| before.EndsAtUtc != after.EndsAtUtc
		|| before.Location != after.Location
		|| before.Opponent != after.Opponent;

	#endregion

	#region Private Methods

	private static string When(Event e) => TeamTime.ShortDateTime(e.StartsAtUtc);

	private static string OpponentPart(Event e) => string.IsNullOrWhiteSpace(e.Opponent) ? "" : $" vs {DiscordMessage.Escape(e.Opponent)}";

	private static string LocationPart(Event e) => string.IsNullOrWhiteSpace(e.Location) ? "" : $" @ {DiscordMessage.Escape(e.Location)}";

	#endregion
}
