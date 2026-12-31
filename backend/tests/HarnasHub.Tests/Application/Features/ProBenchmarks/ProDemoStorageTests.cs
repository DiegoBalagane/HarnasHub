#region Usings

using System.Text;
using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;
using HarnasHub.Application.Features.RoundModel.DeleteTrainingDemo;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks;

/// <summary>Metrics, keyed players and reference values written by pro demo uploads and removals.</summary>
public class ProDemoStorageTests
{
	#region Private Fields

	private const string Key = "demos/0123456789abcdef0123456789abcdef";
	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();
	private readonly TestProBenchmarkLock _lock = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Analysis_stores_metrics_and_values_without_steam_ids_or_names()
	{
		var result = await Analyze("one", TrainingTimelines.Game());

		Assert.True(result.Value.Demo!.HasBenchmarks);
		var json = (await _db.TrainingDemos.SingleAsync()).PlayerMetricsJson!;
		Assert.DoesNotContain("7656119", json);
		Assert.DoesNotContain("Secret", json);
		Assert.Equal(10, ProMetricsJson.Deserialize(MapName.Mirage, json).Players.Count);
		Assert.Equal(5, Kast(MapName.Mirage).PlayersSeen);
		Assert.Equal(5, Kast(null).PlayersSeen);
	}

	[Fact]
	public async Task Analysis_stores_team_measures_without_players()
	{
		await Analyze("one", TrainingTimelines.Game());

		var demo = await _db.TrainingDemos.SingleAsync();
		Assert.Equal(TeamStatsJson.Version, demo.TeamStatsVersion);
		Assert.DoesNotContain("7656119", demo.TeamStatsJson!);
		Assert.DoesNotContain("Secret", demo.TeamStatsJson!);
		Assert.NotEmpty(TeamStatsJson.Deserialize(demo.TeamStatsJson!));
	}

	[Fact]
	public async Task Removing_a_demo_recalculates_the_team_values_too()
	{
		var added = await Analyze("one", TrainingTimelines.Game());
		_db.ProTeamBenchmarks.Add(new Core.Entities.ProTeamBenchmark { Id = Guid.NewGuid(), Measure = TeamMeasures.FullBuy });
		await _db.SaveChangesAsync(CancellationToken.None);

		await new DeleteTrainingDemoHandler(_db, _storage, _lock, NullLogger<DeleteTrainingDemoHandler>.Instance)
			.Handle(new DeleteTrainingDemoCommand(added.Value.Demo!.Id), CancellationToken.None);

		Assert.Empty(_db.ProTeamBenchmarks);
	}

	[Fact]
	public async Task The_same_player_in_two_demos_is_one_player()
	{
		await Analyze("one", TrainingTimelines.Game());
		await Analyze("two", TrainingTimelines.Game(variant: 1));

		var players = (await _db.TrainingDemos.ToListAsync())
			.Select(d => ProMetricsJson.Deserialize(d.MapName, d.PlayerMetricsJson!).Players.Select(p => p.SteamId64).Order().ToList())
			.ToList();
		Assert.Equal(players[0], players[1]);
		Assert.Equal(5, Kast(MapName.Mirage).PlayersSeen);
	}

	[Fact]
	public void Bots_are_not_counted_as_a_player()
	{
		var game = TrainingTimelines.Game();
		var withBot = game with
		{
			Rounds = game.Rounds.Select(r => r with { TerroristSteamIds = [0, .. r.TerroristSteamIds.Skip(1)] }).ToList()
		};

		var players = ProDemoMetrics.Calculate(withBot).Players;

		Assert.Equal(9, players.Count);
		Assert.DoesNotContain(players, p => p.SteamId64 == 0);
	}

	[Fact]
	public async Task A_missing_key_is_never_replaced_while_demos_have_metrics()
	{
		await Analyze("one", TrainingTimelines.Game());
		_storage.Objects.Remove(StoragePlayerKeyProvider.ObjectKey);

		var result = await Analyze("two", TrainingTimelines.Game(variant: 1));

		Assert.Equal("ProBenchmarks.PlayerKeyMissing", result.FirstError.Code);
		Assert.DoesNotContain(StoragePlayerKeyProvider.ObjectKey, _storage.Objects.Keys);
		Assert.Equal(1, await _db.TrainingDemos.CountAsync());
	}

	[Fact]
	public async Task A_storage_outage_fails_the_analysis_without_creating_a_key()
	{
		_storage.ThrowOnExists = new TimeoutException("down");

		var result = await Analyze("one", TrainingTimelines.Game());

		Assert.Equal("RoundModel.SaveFailed", result.FirstError.Code);
		Assert.Empty(_storage.Objects);
		Assert.Empty(_db.TrainingDemos);
	}

	[Fact]
	public async Task A_duplicate_leaves_the_values_alone()
	{
		await Analyze("one", TrainingTimelines.Game());
		var before = await _db.ProBenchmarks.Select(b => b.Id).ToListAsync();

		var result = await Analyze("other file", TrainingTimelines.Game());

		Assert.Equal(AnalyzeTrainingDemoHandler.SameGame, result.Value.DuplicateReason);
		Assert.Equal(before, await _db.ProBenchmarks.Select(b => b.Id).ToListAsync());
	}

	[Fact]
	public async Task A_map_outside_the_pool_is_kept_for_the_model_only()
	{
		var timeline = TrainingTimelines.Game() with { MapName = null, RawMapName = "de_train_x" };

		var result = await Analyze("one", timeline);

		Assert.False(result.Value.Demo!.HasBenchmarks);
		Assert.Empty(_db.ProBenchmarks);
		Assert.DoesNotContain(StoragePlayerKeyProvider.ObjectKey, _storage.Objects.Keys);
	}

	[Fact]
	public async Task Removing_a_demo_recalculates_the_values()
	{
		var first = await Analyze("one", TrainingTimelines.Game());
		var deleter = new DeleteTrainingDemoHandler(_db, _storage, _lock, NullLogger<DeleteTrainingDemoHandler>.Instance);

		await deleter.Handle(new DeleteTrainingDemoCommand(first.Value.Demo!.Id), CancellationToken.None);

		Assert.Empty(_db.ProBenchmarks);
	}

	[Fact]
	public async Task Adding_and_removing_a_demo_save_it_and_the_values_under_the_lock()
	{
		var seen = new List<(int Demos, bool Values)>();
		void Look() => seen.Add((_db.TrainingDemos.Count(), _db.ProBenchmarks.Any()));
		_lock.OnAcquire = Look;
		_lock.OnCommit = Look;

		var added = await Analyze("one", TrainingTimelines.Game());
		await new DeleteTrainingDemoHandler(_db, _storage, _lock, NullLogger<DeleteTrainingDemoHandler>.Instance)
			.Handle(new DeleteTrainingDemoCommand(added.Value.Demo!.Id), CancellationToken.None);

		Assert.Equal([(0, false), (1, true), (1, true), (0, false)], seen);
		Assert.Equal((2, 2, 2), (_lock.Acquired, _lock.Committed, _lock.Released));
	}

	[Fact]
	public async Task A_busy_lock_adds_no_demo_and_leaves_no_file()
	{
		_lock.Busy = 1;

		var result = await Analyze("one", TrainingTimelines.Game());

		Assert.Equal(ErrorType.Conflict, result.FirstError.Type);
		Assert.Equal("ProBenchmarks.RecalculationBusy", result.FirstError.Code);
		Assert.Empty(_db.TrainingDemos);
		Assert.Empty(_db.ProBenchmarks);
		Assert.Equal([StoragePlayerKeyProvider.ObjectKey], _storage.Objects.Keys);
	}

	[Fact]
	public async Task A_busy_lock_removes_no_demo()
	{
		var added = await Analyze("one", TrainingTimelines.Game());
		var files = _storage.Objects.Keys.Order().ToList();
		_lock.Busy = 1;

		var result = await new DeleteTrainingDemoHandler(_db, _storage, _lock, NullLogger<DeleteTrainingDemoHandler>.Instance)
			.Handle(new DeleteTrainingDemoCommand(added.Value.Demo!.Id), CancellationToken.None);

		Assert.Equal("ProBenchmarks.RecalculationBusy", result.FirstError.Code);
		Assert.Equal(1, await _db.TrainingDemos.CountAsync());
		Assert.Equal(files, _storage.Objects.Keys.Order().ToList());
	}

	[Fact]
	public async Task Pro_demos_never_reach_team_data_or_opponents()
	{
		await Analyze("one", TrainingTimelines.Game());

		Assert.Empty(_db.MatchResults);
		Assert.Empty(_db.MatchDemoAnalyses);
		Assert.Empty(_db.PlayerMatchStats);
		Assert.Empty(_db.PlayerMatchMetrics);
		Assert.Empty(_db.OpponentDemoAnalyses);
		Assert.Empty(_db.OpponentReportSnapshots);
		Assert.Empty(_db.FaceitPlayers);
		Assert.Empty(_db.Users);
		// Everything written lives under training/, which no team or opponent feature reads.
		Assert.All(_storage.Objects.Keys, key => Assert.StartsWith("training/", key));
	}

	#endregion

	#region Private Methods

	private async Task<ErrorOr<TrainingDemoAnalysisDto>> Analyze(string content, DemoTimeline timeline)
	{
		_storage.Objects[Key] = Encoding.UTF8.GetBytes(content);
		return await new AnalyzeTrainingDemoHandler(
				_db, _storage, new TestDemoParser(timeline: timeline), new TestCurrentUserService(Guid.NewGuid(), "Manager"),
				new StoragePlayerKeyProvider(_storage, new TestPlayerKeyLock()), _lock, NullLogger<AnalyzeTrainingDemoHandler>.Instance)
			.Handle(new AnalyzeTrainingDemoCommand(Key, new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), "HLTV"),
				CancellationToken.None);
	}

	private Core.Entities.ProBenchmark Kast(MapName? map) => _db.ProBenchmarks.Single(b =>
		b.MapName == map && b.Side == MapSide.T && b.MetricId == (int)PlayerMetricId.Kast);

	#endregion
}
