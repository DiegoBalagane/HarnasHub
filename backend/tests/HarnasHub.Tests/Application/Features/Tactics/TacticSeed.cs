#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.Tactics;

/// <summary>Builds stored tactics for tests; nothing is saved until the context is.</summary>
internal static class TacticSeed
{
	#region Internal Methods

	internal static Tactic Add(
		TestApplicationDbContext dbContext, MapName map = MapName.Mirage, MapSide side = MapSide.T, string name = "B")
	{
		var tactic = new Tactic { Id = Guid.NewGuid(), MapName = map, Side = side, Name = name, CreatedAtUtc = DateTime.UtcNow };
		dbContext.Tactics.Add(tactic);
		return tactic;
	}

	internal static TacticStep AddStep(Tactic tactic, int? second = null, string title = "Cała taktyka")
	{
		var step = new TacticStep
		{
			Id = Guid.NewGuid(),
			TacticId = tactic.Id,
			Order = tactic.Steps.Count,
			Phase = TacticPhase.Other,
			Second = second,
			Title = title
		};
		tactic.Steps.Add(step);
		return step;
	}

	internal static TacticPoint Point(
		int order, float x = 0.5f, float y = 0.5f, string? text = null, Guid? user = null, TeamRole? role = null, Guid? nade = null) =>
		new()
		{
			Id = Guid.NewGuid(),
			Order = order,
			X = x,
			Y = y,
			Description = text,
			AssignedUserId = user,
			AssignedRole = role,
			NadeEntryId = nade
		};

	internal static TacticThrow Throw(int? slot, float? second, float x = 0.5f, float y = 0.5f, GrenadeType type = GrenadeType.Smoke) =>
		new() { Id = Guid.NewGuid(), Slot = slot, Second = second, LandX = x, LandY = y, Type = type };

	#endregion
}
