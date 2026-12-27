#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.GetMyTacticPoints;

/// <summary>Handles <see cref="GetMyTacticPointsQuery"/>.</summary>
public class GetMyTacticPointsHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser)
	: IRequestHandler<GetMyTacticPointsQuery, ErrorOr<List<MyTacticPointDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<MyTacticPointDto>>> Handle(GetMyTacticPointsQuery request, CancellationToken cancellationToken)
	{
		var userId = currentUser.UserId;
		var mainRole = await dbContext.Users
			.Where(u => u.Id == userId)
			.Select(u => u.TeamRole)
			.FirstOrDefaultAsync(cancellationToken);
		var roles = await dbContext.UserSecondaryTeamRoles
			.Where(r => r.UserId == userId)
			.Select(r => r.TeamRole)
			.ToListAsync(cancellationToken);
		if (mainRole is { } role)
		{
			roles.Add(role);
		}

		var tactics = await dbContext.Tactics.AsNoTracking()
			.Include(t => t.Points)
			.Where(t => request.MapName == null || t.MapName == request.MapName)
			.Where(t => t.Points.Any(p => p.AssignedUserId == userId || p.AssignedRole != null))
			.OrderBy(t => t.MapName)
			.ThenBy(t => t.Name)
			.ToListAsync(cancellationToken);

		var mine = tactics
			.SelectMany(t => t.Points
				.OrderBy(p => p.Order)
				.Select((point, index) => (Tactic: t, Point: point, Number: index + 1)))
			.Where(x => x.Point.AssignedUserId == userId || (x.Point.AssignedRole is { } assigned && roles.Contains(assigned)))
			.ToList();

		var nadeIds = mine.Where(x => x.Point.NadeEntryId != null).Select(x => x.Point.NadeEntryId!.Value).ToList();
		var nadeTitles = await dbContext.NadeEntries
			.Where(n => nadeIds.Contains(n.Id))
			.ToDictionaryAsync(n => n.Id, n => n.Title, cancellationToken);

		return mine
			.Select(x => new MyTacticPointDto(
				x.Tactic.Id,
				x.Tactic.Name,
				x.Tactic.MapName.ToString(),
				x.Tactic.Side.ToString(),
				x.Number,
				x.Point.Description,
				x.Point.NadeEntryId is { } nadeId ? nadeTitles.GetValueOrDefault(nadeId) : null))
			.ToList();
	}

	#endregion
}
