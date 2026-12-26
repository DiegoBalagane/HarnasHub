#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Who may change or delete a nade entry.</summary>
public static class NadeAccess
{
	#region Public Methods

	/// <summary>True for the entry's author and for any Coach/Manager.</summary>
	public static bool CanModify(this ICurrentUserService user, NadeEntry entry) =>
		entry.CreatedByUserId == user.UserId || user.Role == "Manager" || user.IsCoach;

	#endregion
}
