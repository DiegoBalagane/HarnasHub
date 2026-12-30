#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>The in-game roles of a member: the main one and the secondary ones.</summary>
public static class MyRolesReader
{
	#region Public Methods

	public static async Task<HashSet<TeamRole>> ReadAsync(IApplicationDbContext dbContext, Guid userId, CancellationToken cancellationToken)
	{
		var mainRole = await dbContext.Users
			.Where(u => u.Id == userId)
			.Select(u => u.TeamRole)
			.FirstOrDefaultAsync(cancellationToken);
		var roles = (await dbContext.UserSecondaryTeamRoles
				.Where(r => r.UserId == userId)
				.Select(r => r.TeamRole)
				.ToListAsync(cancellationToken))
			.ToHashSet();

		if (mainRole is { } role)
		{
			roles.Add(role);
		}

		return roles;
	}

	/// <summary>Whether something assigned to a member or a role is this member's.</summary>
	public static bool IsMine(Guid? assignedUserId, TeamRole? assignedRole, Guid userId, IReadOnlySet<TeamRole> roles) =>
		assignedUserId == userId || (assignedRole is { } role && roles.Contains(role));

	#endregion
}
