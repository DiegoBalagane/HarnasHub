#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>Turns the content of a request into entities, and supplies the content of a brand new tactic.</summary>
public static class TacticContentFactory
{
	#region Public Methods

	/// <summary>Five unassigned players.</summary>
	public static List<TacticPlayerDto> DefaultPlayers() =>
		Enumerable.Range(1, TacticContentRules.PlayerCount)
			.Select(slot => new TacticPlayerDto(slot, DefaultLabel(slot), null))
			.ToList();

	/// <summary>One empty step at the start of the round.</summary>
	public static List<TacticStepDto> DefaultSteps() =>
		[new(TacticPhase.Setup, 0, "Ustawienie", null, null, null, [], [], [])];

	public static string DefaultLabel(int slot) => $"Gracz {slot}";

	public static TacticPlayer ToPlayer(Guid tacticId, TacticPlayerDto player) =>
		new()
		{
			TacticId = tacticId,
			Slot = player.Slot,
			Label = LabelOf(player),
			Task = player.Task,
			AssignedUserId = player.AssignedUserId,
			AssignedRole = player.AssignedRole
		};

	/// <summary>Copies the editable fields onto an existing player of the same slot.</summary>
	public static void Apply(TacticPlayer target, TacticPlayerDto player)
	{
		target.Label = LabelOf(player);
		target.Task = player.Task;
		target.AssignedUserId = player.AssignedUserId;
		target.AssignedRole = player.AssignedRole;
	}

	/// <summary>New step entities, with new ids, ready to be added through the DbSet.</summary>
	public static List<TacticStep> ToSteps(Guid tacticId, IEnumerable<TacticStepDto> steps) =>
		steps.Select((step, index) => ToStep(tacticId, index, step)).ToList();

	#endregion

	#region Private Methods

	private static string LabelOf(TacticPlayerDto player) =>
		string.IsNullOrWhiteSpace(player.Label) ? DefaultLabel(player.Slot) : player.Label.Trim();

	private static TacticStep ToStep(Guid tacticId, int order, TacticStepDto step)
	{
		var id = Guid.NewGuid();

		return new TacticStep
		{
			Id = id,
			TacticId = tacticId,
			Order = order,
			Phase = step.Phase,
			Second = step.Second,
			Title = step.Title,
			Description = step.Description,
			BombX = step.BombX,
			BombY = step.BombY,
			Positions = step.Positions
				.Select(p => new TacticStepPosition
				{
					StepId = id,
					Slot = p.Slot,
					X = p.X,
					Y = p.Y,
					Path = [.. p.Path],
					IsRotation = p.IsRotation,
					Note = p.Note
				})
				.ToList(),
			Throws = step.Throws.Select((t, i) => ToThrow(id, i, t)).ToList(),
			Points = step.Points
				.Select((p, i) => new TacticPoint
				{
					Id = Guid.NewGuid(),
					StepId = id,
					Order = i,
					X = p.X,
					Y = p.Y,
					Description = p.Description,
					NadeEntryId = p.NadeEntryId,
					AssignedUserId = p.AssignedUserId,
					AssignedRole = p.AssignedRole
				})
				.ToList()
		};
	}

	private static TacticThrow ToThrow(Guid stepId, int order, TacticThrowDto grenade) =>
		new()
		{
			Id = Guid.NewGuid(),
			StepId = stepId,
			Order = order,
			Slot = grenade.Slot,
			Type = grenade.Type,
			ThrowX = grenade.ThrowX,
			ThrowY = grenade.ThrowY,
			LandX = grenade.LandX,
			LandY = grenade.LandY,
			Second = grenade.Second,
			Purpose = grenade.Purpose,
			NadeEntryId = grenade.NadeEntryId,
			Lineup = grenade.Lineup is { } lineup
				? new TacticThrowLineup
				{
					X = lineup.X,
					Y = lineup.Y,
					Z = lineup.Z,
					Pitch = lineup.Pitch,
					Yaw = lineup.Yaw,
					Movement = lineup.Movement,
					Crouched = lineup.Crouched,
					ApproachX = lineup.ApproachX,
					ApproachY = lineup.ApproachY
				}
				: null
		};

	#endregion
}
