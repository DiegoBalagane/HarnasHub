#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadeSkills;

/// <summary>Handles <see cref="GetNadeSkillsQuery"/>: only current squad members are listed.</summary>
public class GetNadeSkillsHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetNadeSkillsQuery, ErrorOr<List<NadeSkillDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<NadeSkillDto>>> Handle(GetNadeSkillsQuery request, CancellationToken cancellationToken)
	{
		var rows = await dbContext.NadeSkills.AsNoTracking()
			.Join(
				dbContext.Users.WherePlaysInSquad(),
				skill => skill.UserId,
				user => user.Id,
				(skill, user) => new { skill.NadeEntryId, skill.UserId, skill.Level, user.DisplayName, user.InGameNickname })
			.ToListAsync(cancellationToken);

		return rows
			.Select(r => new NadeSkillDto(r.NadeEntryId, r.UserId, r.InGameNickname ?? r.DisplayName, r.Level.ToString()))
			.OrderBy(r => r.Name)
			.ToList();
	}

	#endregion
}
