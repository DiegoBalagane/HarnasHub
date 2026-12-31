#region Usings

using System.Diagnostics;
using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.GenerateBestPlays;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Xunit.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class GenerateBestPlaysHandlerTests(ITestOutputHelper output)
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Without_a_model_the_table_rates_the_throws_and_names_nobody()
	{
		await SeedAsync(4);
		_db.NadeEntries.Add(new NadeEntry
		{
			Id = Guid.NewGuid(),
			Title = "Known",
			MapName = MapName.Mirage,
			Type = GrenadeType.Smoke,
			Side = MapSide.T,
			LandingX = 0.2f,
			LandingY = 0.2f
		});
		await _db.SaveChangesAsync();

		var result = (await RunAsync()).Value;

		Assert.Equal((ChanceSource.Table, (int?)null), (result.ChanceSource, result.ModelVersion));
		Assert.Equal((4, 0, 4, 24), (result.Matches, result.SkippedMatches, result.Series, result.Rounds));
		var nade = Assert.Single(result.Nades);
		Assert.Equal(12, nade.Rounds);
		Assert.Equal(_db.NadeEntries.Single().Id, nade.ExistingNadeId);
		Assert.NotNull(result.NadesShortage);
		var json = JsonSerializer.Serialize(result);
		Assert.DoesNotContain("765611", json);
		Assert.DoesNotContain("Secret", json);
	}

	[Fact]
	public async Task A_repeated_round_is_told_from_the_setup_to_the_end_without_naming_anybody()
	{
		await SeedAsync(4, withPositions: true);

		var result = (await RunAsync()).Value;

		var tactic = Assert.Single(result.Tactics);
		Assert.Equal((3, RoundKind.Any), (result.Version, result.RoundKind));
		Assert.Equal("Wbicie na A", tactic.Name);
		Assert.Equal((12, 12, 4), (tactic.Rounds, tactic.Wins, tactic.Series));
		Assert.Contains(tactic.DemoId, _db.TrainingDemos.Select(d => d.Id));
		Assert.InRange(tactic.RoundNumber, 2, 4);
		Assert.Equal(
			[PlayPhase.Setup, PlayPhase.ExecuteA, PlayPhase.Plant, PlayPhase.PostPlant, PlayPhase.Other],
			tactic.Steps.Select(s => s.Phase));
		Assert.All(tactic.Steps.Take(4), s => Assert.Equal(5, s.Positions.Count));
		Assert.Single(tactic.Steps.SelectMany(s => s.Throws));
		Assert.DoesNotContain("Secret", JsonSerializer.Serialize(result));
	}

	[Fact]
	public async Task The_active_model_rates_the_throws_when_there_is_one()
	{
		await SeedAsync(4);
		var model = RoundModelTraining.Run(SyntheticMatches.Create(4, rounds: 2), [], DataSplit.Empty, null, false, null, CancellationToken.None).Model!;
		_db.RoundModelVersions.Add(new RoundModelVersion
		{
			Id = Guid.NewGuid(),
			Number = 3,
			FeatureVersion = RoundFeatures.Version,
			ModelJson = model.ToJson(),
			EvaluationJson = "{}",
			SplitJson = DataSplit.Empty.ToJson(),
			IsActive = true
		});
		await _db.SaveChangesAsync();

		var result = (await RunAsync()).Value;

		Assert.Equal((ChanceSource.Model, (int?)3), (result.ChanceSource, result.ModelVersion));
	}

	[Fact]
	public async Task A_game_stored_twice_counts_once_and_the_order_of_files_does_not_matter()
	{
		await SeedAsync(4);
		var first = (await RunAsync()).Value;

		await using var other = TestApplicationDbContext.Create();
		foreach (var demo in _db.TrainingDemos.AsEnumerable().Reverse().ToList())
		{
			other.TrainingDemos.Add(Copy(demo, demo.TimelineObjectKey));
		}

		var repeated = _db.TrainingDemos.First();
		_storage.Objects["copy"] = _storage.Objects[repeated.TimelineObjectKey];
		other.TrainingDemos.Add(Copy(repeated, "copy"));
		await other.SaveChangesAsync();
		var second = (await Handler(other, _storage).Handle(Command(), CancellationToken.None)).Value;

		Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
	}

	[Fact]
	public async Task A_pistol_round_play_is_found_and_saved_as_pistol()
	{
		await SeedAsync(4, withPositions: true, numbers: [1, 13]);

		var result = (await RunAsync(RoundKind.Pistol)).Value;

		var tactic = Assert.Single(result.Tactics);
		Assert.Equal(RoundKind.Pistol, result.RoundKind);
		Assert.Equal((EconomyType.Pistol, 8, 8, 8), (tactic.Economy, tactic.Rounds, tactic.Wins, tactic.TotalRounds));
		Assert.Null(tactic.ExpectedWinRate);
	}

	[Fact]
	public async Task A_kind_nobody_played_is_said_instead_of_an_empty_result()
	{
		await SeedAsync(4, withPositions: true);

		var result = (await RunAsync(RoundKind.Pistol)).Value;

		Assert.Empty(result.Tactics);
		Assert.Empty(result.Nades);
		Assert.Equal((4, 0), (result.Matches, result.SkippedMatches));
		Assert.Contains("ani jednej pistolówki", result.TacticsShortage);
		Assert.Contains("ani jednej pistolówki", result.NadesShortage);
	}

	[Fact]
	public async Task No_demos_give_empty_lists_with_reasons()
	{
		var result = (await RunAsync()).Value;

		Assert.Empty(result.Nades);
		Assert.Empty(result.Tactics);
		Assert.NotNull(result.NadesShortage);
		Assert.NotNull(result.TacticsShortage);
	}

	[Fact]
	public async Task Missing_storage_is_an_error()
	{
		var result = await Handler(_db, new TestFileStorage(isConfigured: false)).Handle(Command(), CancellationToken.None);

		Assert.Equal("BestPlays.StorageNotConfigured", result.FirstError.Code);
	}

	[Fact]
	public async Task A_hundred_timelines_are_processed_within_a_minute()
	{
		await SeedAsync(100);

		var watch = Stopwatch.StartNew();
		var result = (await RunAsync()).Value;
		watch.Stop();

		output.WriteLine($"100 timelines: {watch.Elapsed.TotalSeconds:F1} s");
		Assert.Equal(100, result.Matches);
		Assert.True(watch.Elapsed < TimeSpan.FromSeconds(60), $"took {watch.Elapsed}");
	}

	[Theory]
	[InlineData(MapName.Mirage, 5, 3, true)]
	[InlineData(MapName.Dust2, 5, 3, false)]
	[InlineData(MapName.Inferno, 5, 3, false)]
	[InlineData(MapName.Mirage, 0, 0, false)]
	[InlineData(MapName.Mirage, 20, 10, true)]
	[InlineData(MapName.Mirage, 21, 3, false)]
	[InlineData(MapName.Mirage, -1, 3, false)]
	[InlineData(MapName.Mirage, 5, 11, false)]
	public void Validator_limits_map_and_counts(MapName map, int nades, int tactics, bool valid) =>
		Assert.Equal(valid, new GenerateBestPlaysCommandValidator()
			.Validate(new GenerateBestPlaysCommand(map, MapSide.T, nades, tactics)).IsValid);

	#endregion

	#region Private Methods

	private static TrainingDemo Copy(TrainingDemo demo, string key) => new()
	{
		Id = Guid.NewGuid(),
		MapName = demo.MapName,
		RoundsCount = demo.RoundsCount,
		TimelineObjectKey = key,
		ContentHash = demo.ContentHash,
		GameSignature = demo.GameSignature,
		SeriesKey = demo.SeriesKey
	};

	private static GenerateBestPlaysCommand Command() => new(MapName.Mirage, MapSide.T, 5, 3);

	private static GenerateBestPlaysHandler Handler(TestApplicationDbContext db, TestFileStorage storage) =>
		new(db, storage, new TestJobProgress(), NullLogger<GenerateBestPlaysHandler>.Instance);

	private Task<ErrorOr.ErrorOr<BestPlaysDto>> RunAsync(RoundKind kind = RoundKind.Any) =>
		Handler(_db, _storage).Handle(Command() with { RoundKind = kind }, CancellationToken.None);

	// Six rounds a demo: a smoke to one spot wins, a smoke to another spot loses. Thrown late, so the result is what
	// follows the throw. With positions the won rounds are also the same attack on A.
	private async Task SeedAsync(int demos, bool withPositions = false, int[]? numbers = null)
	{
		var rounds = (numbers ?? [2, 3, 4, 5, 6, 7])
			.Select(n => RoundTimelineFactory.Round(n, numbers is not null || n < 5 ? MapSide.T : MapSide.CT))
			.ToList();
		var grenades = rounds.Select(r =>
		{
			var land = r.Number < 5 ? 0.2f : 0.8f;
			return new DemoGrenade(
				r.Number, r.Number, DemoGrenadeType.Smoke, 1, "Secret", MapSide.T, 90f,
				new DemoPosition(land * 5000f, 0, 0, land, 0.5f), new DemoPosition(land * 5000f, 2000f, 0, land, land))
			{
				Lineup = PlayFactory.Lineup
			};
		}).ToList();

		var timeline = withPositions ? Attack(rounds) : RoundTimelineFactory.Timeline(rounds) with { Grenades = grenades };
		for (var i = 0; i < demos; i++)
		{
			var demo = TrainingTimelines.Demo(i, rounds: 6);
			await TrainingTimelines.StoreAsync(_storage, demo.TimelineObjectKey, timeline);
			_db.TrainingDemos.Add(demo);
		}

		await _db.SaveChangesAsync();
	}

	private static DemoTimeline Attack(IReadOnlyList<DemoTimelineRound> rounds)
	{
		static DemoPosition Position(Spot spot) => new(spot.X, spot.Y, spot.Z, spot.RadarX, spot.RadarY);

		var won = rounds.Where(r => r.WinnerSide == MapSide.T).Select(r => r.Number).ToHashSet();
		return RoundTimelineFactory.Timeline(
			rounds
				.Select(r => won.Contains(r.Number)
					? r with { BombPlant = new DemoBombEvent(50f, 2, "Secret", 7, Position(PlayFactory.SiteA)) { Site = DemoBombSite.A } }
					: r)
				.ToList(),
			tracks: rounds.SelectMany(r => won.Contains(r.Number)
				? RoundTimelineFactory.TeamA
					.Select(id => PlayFactory.Track(r.Number, id, 100, (0, PlayFactory.TSpawn), (40, PlayFactory.SiteA)))
					.Concat(RoundTimelineFactory.TeamB.Select(id => PlayFactory.Track(r.Number, id, 100, (0, PlayFactory.At(0f, 3000f)))))
				: RoundTimelineFactory.TeamA.Concat(RoundTimelineFactory.TeamB)
					.Select(id => RoundTimelineFactory.Track(id, 0, [100], r.Number))).ToList()) with
		{
			Grenades = won
				.Select(n => new DemoGrenade(
					n, n, DemoGrenadeType.Smoke, 1, "Secret", MapSide.T, 38f,
					Position(PlayFactory.At(0f, 2000f)), Position(PlayFactory.SiteA))
				{ Lineup = PlayFactory.Lineup })
				.ToList()
		};
	}

	#endregion
}
