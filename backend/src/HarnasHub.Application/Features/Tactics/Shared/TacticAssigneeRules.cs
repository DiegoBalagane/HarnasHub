#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>Who can be newly given a place in a tactic.</summary>
internal static class TacticAssigneeRules
{
	#region Public Methods

	/// <summary>Refuses a coach outside the main five, who doesn't play matches. Pass only new assignments: one stored
	/// earlier has to survive a save, so that nothing disappears without the editor choosing it.</summary>
	public static async Task<Error?> CheckNewAsync(
		IApplicationDbContext dbContext, IEnumerable<Guid?> assignedUserIds, CancellationToken cancellationToken)
	{
		var ids = assignedUserIds.OfType<Guid>().Distinct().ToList();

		if (ids.Count == 0)
		{
			return null;
		}

		var coach = await dbContext.Users.AsNoTracking()
			.Where(u => ids.Contains(u.Id) && u.IsCoach && u.RosterSlot != RosterSlot.Main)
			.Select(u => u.InGameNickname ?? u.DisplayName)
			.FirstOrDefaultAsync(cancellationToken);

		return coach is null ? null : TacticErrors.CoachDoesNotPlay(coach);
	}

	#endregion
}
