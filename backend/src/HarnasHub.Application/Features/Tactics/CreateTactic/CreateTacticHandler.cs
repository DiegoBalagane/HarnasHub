using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Entities;
using MediatR;

namespace HarnasHub.Application.Features.Tactics.CreateTactic;

/// <summary>Handles <see cref="CreateTacticCommand"/>; a tactic without content gets five players and one empty step.</summary>
public class CreateTacticHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<CreateTacticCommand, ErrorOr<TacticDetailDto>>
{
	#region Public Methods

	public async Task<ErrorOr<TacticDetailDto>> Handle(CreateTacticCommand request, CancellationToken cancellationToken)
	{
		var assigned = (request.Players?.Select(p => p.AssignedUserId) ?? [])
			.Concat(request.Steps?.SelectMany(s => s.Points).Select(p => p.AssignedUserId) ?? []);

		if (await TacticAssigneeRules.CheckNewAsync(dbContext, assigned, cancellationToken) is { } refused)
		{
			return refused;
		}

		var tactic = new Tactic
		{
			Id = Guid.NewGuid(),
			MapName = request.MapName,
			Side = request.Side,
			Name = request.Name,
			Economy = request.Economy,
			Note = request.Note,
			CreatedByUserId = currentUser.UserId,
			CreatedAtUtc = DateTime.UtcNow
		};

		var players = (request.Players ?? TacticContentFactory.DefaultPlayers())
			.Select(p => TacticContentFactory.ToPlayer(tactic.Id, p));
		var steps = TacticContentFactory.ToSteps(tactic.Id, request.Steps ?? TacticContentFactory.DefaultSteps());

		if (request.AddThrowsToNadeLibrary)
		{
			await LinkThrowsAsync(tactic, steps, cancellationToken);
		}

		dbContext.Tactics.Add(tactic);
		dbContext.TacticPlayers.AddRange(players);
		dbContext.TacticSteps.AddRange(steps);
		await dbContext.SaveChangesAsync(cancellationToken);

		await realtimeNotifier.NotifyAsync("tactics", cancellationToken);
		if (request.AddThrowsToNadeLibrary)
		{
			await realtimeNotifier.NotifyAsync("nades", cancellationToken);
		}

		return await TacticContentReader.ReadAsync(dbContext, tactic, currentUser.UserId, cancellationToken);
	}

	#endregion

	#region Private Methods

	/// <summary>Gives every throw with a known start and no library entry one.</summary>
	private async Task LinkThrowsAsync(Tactic tactic, List<TacticStep> steps, CancellationToken cancellationToken)
	{
		var linker = await NadeLibraryLinker.LoadAsync(dbContext, tactic.MapName, tactic.Side, currentUser.UserId, cancellationToken);

		foreach (var grenade in steps.SelectMany(s => s.Throws))
		{
			if (grenade.NadeEntryId is null && grenade.ThrowX is not null && grenade.ThrowY is not null)
			{
				grenade.NadeEntryId = linker.LinkOrCreate(
					grenade.Type, grenade.ThrowX, grenade.ThrowY, grenade.LandX, grenade.LandY, null, grenade.Purpose);
			}
		}
	}

	#endregion
}
