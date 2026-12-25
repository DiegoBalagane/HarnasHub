using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Common.Querying;

/// <summary>Shared membership rule for attendance and availability lists.</summary>
public static class SquadQueries
{
	#region Public Methods

	/// <summary>Everyone who declares availability and attendance: no Guests and no Coach; a missing roster slot counts as bench.</summary>
	public static IQueryable<User> WherePlaysInSquad(this IQueryable<User> users) =>
		users.Where(user => user.AccessLevel != AccessLevel.Guest && !user.IsCoach);

	#endregion
}
