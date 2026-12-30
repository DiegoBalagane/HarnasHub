#region Usings

using HarnasHub.Application.Common.Maps;
using HarnasHub.Application.Features.Tactics.Shared.Matching;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Tactics.Shared.Matching;

public class TacticEffectivenessAggregatorTests
{
	#region Public Methods

	[Fact]
	public void Should_count_rounds_wins_and_matches_per_tactic_and_list_unplayed_tactics()
	{
		var played = new TacticTarget(Guid.NewGuid(), "A split", MapSide.T, [new TacticTargetPoint(0.5f, 0.5f, false, null)]);
		var unplayed = new TacticTarget(Guid.NewGuid(), "B rush", MapSide.T, [new TacticTargetPoint(0.1f, 0.1f, false, null)]);
		IReadOnlyList<RoundSignature> first = [Round(1, true), Round(2, false), Round(3, true, far: true)];
		IReadOnlyList<RoundSignature> second = [Round(1, true)];

		var report = TacticEffectivenessAggregator.Aggregate(MapName.Mirage, true, [first, second], [played, unplayed], 1);

		Assert.Equal(2, report.MatchesAnalyzed);
		Assert.Equal(1, report.MatchesSkipped);
		Assert.Equal(4, report.RoundsAnalyzed);
		Assert.Equal(3, report.RoundsMatched);
		var a = report.Tactics.Single(t => t.TacticId == played.TacticId);
		Assert.Equal((3, 2, 2), (a.RoundsPlayed, a.RoundsWon, a.Matches));
		var b = report.Tactics.Single(t => t.TacticId == unplayed.TacticId);
		Assert.Equal((0, 0, 0), (b.RoundsPlayed, b.RoundsWon, b.Matches));
	}

	[Fact]
	public async Task Should_load_points_linked_to_library_nades_as_typed_grenade_points()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var nade = new NadeEntry { Id = Guid.NewGuid(), MapName = MapName.Mirage, Type = GrenadeType.Molotov, Title = "Molo", CreatedAtUtc = DateTime.UtcNow };
		var tactic = new Tactic
		{
			Id = Guid.NewGuid(),
			MapName = MapName.Mirage,
			Side = MapSide.T,
			Name = "A exec",
			CreatedAtUtc = DateTime.UtcNow
		};
		var step = TacticSeed.AddStep(tactic);
		step.Points.Add(TacticSeed.Point(1, 0.1f, 0.2f, nade: nade.Id));
		step.Points.Add(TacticSeed.Point(2, 0.3f, 0.4f));
		dbContext.NadeEntries.Add(nade);
		dbContext.Tactics.Add(tactic);
		dbContext.Tactics.Add(new Tactic { Id = Guid.NewGuid(), MapName = MapName.Ancient, Side = MapSide.T, Name = "Other map", CreatedAtUtc = DateTime.UtcNow });
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var targets = await TacticEffectivenessAggregator.LoadTargetsAsync(dbContext, MapName.Mirage, CancellationToken.None);

		var target = Assert.Single(targets);
		Assert.Contains(target.Points, p => p.IsGrenade && p.GrenadeType == GrenadeType.Molotov);
		Assert.Contains(target.Points, p => !p.IsGrenade && p.GrenadeType is null);
	}

	[Fact]
	public async Task Should_load_early_throws_and_one_early_step_without_spawns()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var spawn = Centre(MapZoneKind.TSpawn);
		var mid = Centre(MapZoneKind.Mid);
		var tactic = TacticSeed.Add(dbContext, name: "A exec");
		var setup = TacticSeed.AddStep(tactic, 12);
		setup.Positions.Add(new TacticStepPosition { Slot = 1, X = 0.9f, Y = 0.9f });
		var control = TacticSeed.AddStep(tactic, 20);
		control.Positions.Add(new TacticStepPosition { Slot = 1, X = spawn.X, Y = spawn.Y });
		control.Positions.Add(new TacticStepPosition { Slot = 2, X = mid.X, Y = mid.Y });
		control.Throws.Add(TacticSeed.Throw(1, 22f));
		control.Throws.Add(TacticSeed.Throw(2, 30f, type: GrenadeType.Flash));
		control.Throws.Add(TacticSeed.Throw(3, 41f));
		var sparse = TacticSeed.Add(dbContext, name: "Too little");
		TacticSeed.AddStep(sparse, 15).Throws.Add(TacticSeed.Throw(1, 15f));
		await dbContext.SaveChangesAsync(CancellationToken.None);

		var targets = await TacticEffectivenessAggregator.LoadTargetsAsync(dbContext, MapName.Mirage, CancellationToken.None);

		var full = targets.Single(t => t.TacticId == tactic.Id);
		Assert.Equal(2, full.Points.Count(p => p.IsGrenade));
		var position = Assert.Single(full.Points, p => !p.IsGrenade);
		Assert.Equal((mid.X, mid.Y), (position.X, position.Y));
		Assert.Empty(targets.Single(t => t.TacticId == sparse.Id).Points);
	}

	#endregion

	#region Private Methods

	private static (float X, float Y) Centre(MapZoneKind kind)
	{
		var polygon = MapZones.For(MapName.Mirage).First(z => z.Kind == kind).Polygon;
		return (polygon.Average(p => p.X), polygon.Average(p => p.Y));
	}

	private static RoundSignature Round(int number, bool won, bool far = false) =>
		new(number, MapSide.T, won, true, [far ? new SignaturePoint(0.9f, 0.9f) : new SignaturePoint(0.5f, 0.5f)], []);

	#endregion
}
