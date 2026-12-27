#region Usings

using System.Globalization;
using System.Text;
using HarnasHub.Core.Entities;

#endregion

namespace HarnasHub.Application.Features.Calendar.Shared;

/// <summary>Writes events as an iCalendar (RFC 5545) document. Only titles, times and opponents go in: the link is a
/// bearer secret kept by third-party calendar apps, and places or links often hold server passwords.</summary>
public static class CalendarFeedBuilder
{
	#region Private Fields

	/// <summary>Length given to an event without an end time.</summary>
	private static readonly TimeSpan DefaultDuration = TimeSpan.FromHours(2);

	private const int MaxLineOctets = 75;

	#endregion

	#region Public Methods

	/// <summary>The whole feed with CRLF line ends.</summary>
	public static string Build(IEnumerable<Event> events)
	{
		var feed = new StringBuilder();
		Append(feed, "BEGIN:VCALENDAR");
		Append(feed, "VERSION:2.0");
		Append(feed, "PRODID:-//HarnasHub//Calendar//PL");
		Append(feed, "X-WR-CALNAME:HarnasHub");

		foreach (var calendarEvent in events)
		{
			var opponent = string.IsNullOrWhiteSpace(calendarEvent.Opponent) ? "" : $" vs {calendarEvent.Opponent}";
			Append(feed, "BEGIN:VEVENT");
			Append(feed, $"UID:{calendarEvent.Id:N}@harnashub");
			Append(feed, $"DTSTAMP:{Stamp(calendarEvent.CreatedAtUtc)}");
			Append(feed, $"DTSTART:{Stamp(calendarEvent.StartsAtUtc)}");
			Append(feed, $"DTEND:{Stamp(calendarEvent.EndsAtUtc ?? calendarEvent.StartsAtUtc + DefaultDuration)}");
			Append(feed, $"SUMMARY:{Escape($"{MatchEventFormatter.TypeLabel(calendarEvent.Type)}: {calendarEvent.Title}{opponent}")}");
			Append(feed, "END:VEVENT");
		}

		Append(feed, "END:VCALENDAR");
		return feed.ToString();
	}

	#endregion

	#region Private Methods

	private static string Stamp(DateTime utc) => utc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

	/// <summary>Escapes a text value, so a title can never start a new property.</summary>
	private static string Escape(string text) => text
		.Replace("\\", "\\\\")
		.Replace(";", "\\;")
		.Replace(",", "\\,")
		.Replace("\r\n", "\\n")
		.Replace("\n", "\\n")
		.Replace("\r", "\\n");

	/// <summary>Adds one content line, folded so that no physical line exceeds 75 octets.</summary>
	private static void Append(StringBuilder feed, string line)
	{
		var octets = 0;
		foreach (var rune in line.EnumerateRunes())
		{
			if (octets + rune.Utf8SequenceLength > MaxLineOctets)
			{
				feed.Append("\r\n ");
				octets = 1;
			}

			feed.Append(rune.ToString());
			octets += rune.Utf8SequenceLength;
		}

		feed.Append("\r\n");
	}

	#endregion
}
