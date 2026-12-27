#region Usings

using HarnasHub.Application.Common.Time;

#endregion

namespace HarnasHub.Application.Features.Calendar.Shared;

/// <summary>Start times of a weekly series, keeping the team's wall-clock hour across daylight saving changes.</summary>
public static class EventRecurrence
{
	#region Public Fields

	/// <summary>Longest series that can be created at once.</summary>
	public const int MaxWeeks = 16;

	#endregion

	#region Public Methods

	/// <summary>The first start plus every later day of the chosen weekdays within <paramref name="weeks"/> weeks of it.</summary>
	public static List<DateTime> Starts(DateTime firstUtc, IReadOnlyCollection<DayOfWeek>? repeatOn, int weeks)
	{
		var starts = new List<DateTime> { firstUtc };
		if (repeatOn is null || repeatOn.Count == 0)
		{
			return starts;
		}

		var firstLocal = TeamTime.ToLocal(firstUtc);
		for (var offset = 1; offset < weeks * 7; offset++)
		{
			var local = firstLocal.AddDays(offset);
			if (repeatOn.Contains(local.DayOfWeek))
			{
				starts.Add(TeamTime.ToUtc(local));
			}
		}

		return starts;
	}

	#endregion
}
