using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Features.Goals.Shared;

/// <summary>Who may reach whose goals: everyone their own, the staff anybody's.</summary>
public static class GoalAccess
{
	/// <summary>Whether the signed-in member may read or change the goals of <paramref name="userId"/>.</summary>
	public static bool CanReach(ICurrentUserService currentUser, Guid userId) =>
		userId == currentUser.UserId || currentUser.IsCoach || currentUser.Role == nameof(AccessLevel.Manager);
}
