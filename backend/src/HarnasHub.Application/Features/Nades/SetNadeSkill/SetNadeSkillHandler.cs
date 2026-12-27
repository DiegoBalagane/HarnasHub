#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Nades.SetNadeSkill;

/// <summary>Handles <see cref="SetNadeSkillCommand"/>.</summary>
public class SetNadeSkillHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<SetNadeSkillCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(SetNadeSkillCommand request, CancellationToken cancellationToken)
	{
		if (!await dbContext.NadeEntries.AnyAsync(n => n.Id == request.NadeId, cancellationToken))
		{
			return NadeErrors.NotFound;
		}

		var skill = await dbContext.NadeSkills
			.FirstOrDefaultAsync(s => s.NadeEntryId == request.NadeId && s.UserId == currentUser.UserId, cancellationToken);

		if (request.Level is not { } level)
		{
			if (skill is not null)
			{
				dbContext.NadeSkills.Remove(skill);
			}
		}
		else
		{
			if (skill is null)
			{
				skill = new NadeSkill { Id = Guid.NewGuid(), NadeEntryId = request.NadeId, UserId = currentUser.UserId };
				dbContext.NadeSkills.Add(skill);
			}

			skill.Level = level;
			skill.UpdatedAtUtc = DateTime.UtcNow;
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("nades", cancellationToken);

		return Result.Success;
	}

	#endregion
}
