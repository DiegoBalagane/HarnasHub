#region Usings

using HarnasHub.Application.Common.Jobs;
using HarnasHub.Application.Features.Jobs.Shared;
using HarnasHub.Application.Features.ProBenchmarks.DeleteProRoles;
using HarnasHub.Application.Features.ProBenchmarks.DismissProDemoJob;
using HarnasHub.Application.Features.ProBenchmarks.GetProBenchmarks;
using HarnasHub.Application.Features.ProBenchmarks.GetProDemos;
using HarnasHub.Application.Features.ProBenchmarks.SetProRoles;
using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Application.Features.RoundModel;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks;

/// <summary>The upload list, the roles and the stored values of the pro demo tab.</summary>
public class ProPanelHandlerTests
{
	#region Private Fields

	private const string SteamId = "76561198000000001";
	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();

	#endregion

	#region Public Methods

	[Fact]
	public async Task The_list_shows_unfinished_failed_and_duplicate_uploads_and_only_finished_ones_can_be_removed()
	{
		_db.TrainingDemos.Add(TrainingTimelines.Demo(1));
		var queued = Job(BackgroundJobStatus.Queued, "a.dem");
		var failed = Job(BackgroundJobStatus.Failed, "b.dem", error: "zła demka");
		var duplicate = Job(BackgroundJobStatus.Succeeded, "c.dem", result: """{"demo":null,"duplicateReason":"Ten plik jest już dodany."}""");
		var added = Job(BackgroundJobStatus.Succeeded, "d.dem", result: """{"demo":null,"duplicateReason":null}""");
		var old = Job(BackgroundJobStatus.Failed, "e.dem");
		old.CreatedAtUtc = DateTime.UtcNow.AddDays(-8);
		var other = Job(BackgroundJobStatus.Failed, "f.dem");
		other.Kind = JobKinds.AnalyzeOpponentDemo;
		_db.BackgroundJobs.AddRange(queued, failed, duplicate, added, old, other);
		await _db.SaveChangesAsync(CancellationToken.None);

		var list = (await new GetProDemosHandler(_db, _storage).Handle(new GetProDemosQuery(), CancellationToken.None)).Value;
		var dismiss = new DismissProDemoJobHandler(_db);
		var running = await dismiss.Handle(new DismissProDemoJobCommand(queued.Id), CancellationToken.None);
		var foreign = await dismiss.Handle(new DismissProDemoJobCommand(other.Id), CancellationToken.None);
		var removed = await dismiss.Handle(new DismissProDemoJobCommand(failed.Id), CancellationToken.None);

		Assert.Single(list.Demos);
		Assert.Equal(["a.dem", "b.dem", "c.dem"], list.Jobs.Select(j => j.FileName).Order());
		Assert.Equal("zła demka", list.Jobs.Single(j => j.FileName == "b.dem").Error);
		Assert.Equal("Ten plik jest już dodany.", list.Jobs.Single(j => j.FileName == "c.dem").DuplicateReason);
		Assert.True(running.IsError);
		Assert.True(foreign.IsError);
		Assert.False(removed.IsError);
		Assert.Equal(5, await _db.BackgroundJobs.CountAsync());
	}

	[Fact]
	public async Task Roles_are_stored_under_keyed_hashes_and_can_be_removed()
	{
		var handler = Roles();

		var saved = await handler.Handle(
			new SetProRolesCommand($$"""{ "{{SteamId}}": { "default": "AWPer", "mirage:ct": "Support" }, "1": "" }"""), CancellationToken.None);
		var again = await handler.Handle(new SetProRolesCommand($$"""{ "{{SteamId}}": "AWPer" }"""), CancellationToken.None);

		Assert.Equal(1, saved.Value.Players);
		Assert.Equal(1, again.Value.Players);
		var role = await _db.ProPlayerRoles.SingleAsync();
		Assert.NotEqual(long.Parse(SteamId), role.PlayerKey);
		Assert.Equal(("default", TeamRole.AWPer), (role.Scope, role.Role));

		await new DeleteProRolesHandler(_db).Handle(new DeleteProRolesCommand(), CancellationToken.None);

		Assert.Empty(_db.ProPlayerRoles);
	}

	[Fact]
	public async Task A_bad_role_file_changes_nothing()
	{
		var result = await Roles().Handle(new SetProRolesCommand("""{ "nick": "AWPer" }"""), CancellationToken.None);

		Assert.Equal("ProBenchmarks.InvalidRoleFile", result.FirstError.Code);
		Assert.Empty(_storage.Objects);
		Assert.False(new SetProRolesCommandValidator().Validate(new SetProRolesCommand("")).IsValid);
		Assert.False(new SetProRolesCommandValidator().Validate(new SetProRolesCommand(new string('x', 100_001))).IsValid);
	}

	[Fact]
	public async Task Values_are_listed_with_their_sample_minimum()
	{
		_db.ProBenchmarks.Add(new ProBenchmark { Id = Guid.NewGuid(), MetricId = 6, Variant = "", PlayersSeen = 2, Players = 2 });
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new GetProBenchmarksHandler(_db).Handle(new GetProBenchmarksQuery(), CancellationToken.None);

		var value = Assert.Single(result.Value.Values);
		Assert.Equal((BenchmarkRow.DefaultMinimumPlayers, 100, (string?)null), (result.Value.MinimumPlayers, value.MinimumSample, value.Variant));
	}

	[Fact]
	public void The_file_name_is_limited()
	{
		var command = new AnalyzeTrainingDemoCommand(
			"demos/0123456789abcdef0123456789abcdef", DateTime.UtcNow, "HLTV", new string('a', 201));

		Assert.False(new AnalyzeTrainingDemoCommandValidator().Validate(command).IsValid);
	}

	#endregion

	#region Private Methods

	private SetProRolesHandler Roles() =>
		new(_db, _storage, new StoragePlayerKeyProvider(_storage), NullLogger<SetProRolesHandler>.Instance);

	private static BackgroundJob Job(BackgroundJobStatus status, string fileName, string? error = null, string? result = null) => new()
	{
		Id = Guid.NewGuid(),
		Kind = JobKinds.AnalyzeTrainingDemo,
		Status = status,
		PayloadJson = System.Text.Json.JsonSerializer.Serialize(
			new AnalyzeTrainingDemoCommand("demos/x", DateTime.UtcNow, "HLTV", fileName), JobJson.Options),
		ErrorMessage = error,
		ResultJson = result,
		CreatedAtUtc = DateTime.UtcNow
	};

	#endregion
}
