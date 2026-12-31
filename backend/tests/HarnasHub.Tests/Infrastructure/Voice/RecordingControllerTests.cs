using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Voice;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace HarnasHub.Tests.Infrastructure.Voice;

public sealed class RecordingControllerTests : IAsyncLifetime
{
	#region Private Fields

	private const string Channel = "10";
	private readonly ManualTime _time = new();
	private readonly TestFileStorage _storage = new();
	private readonly TestRealtimeNotifier _notifier = new();
	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly CancellationTokenSource _stop = new();
	private readonly FakeVoiceGateway _gateway = new();
	private readonly List<Task> _finalizers = [];
	private RecordingController _controller = null!;

	#endregion

	#region Public Methods

	public async Task InitializeAsync()
	{
		_controller = Create();
		_gateway.Enter("1");
		await _controller.RecoverAsync(CancellationToken.None);
	}

	public async Task DisposeAsync()
	{
		await _controller.SuspendAsync(CancellationToken.None);
		await _stop.CancelAsync();
		await Task.WhenAll(_finalizers);
		await _db.DisposeAsync();
	}

	[Fact]
	public async Task Records_one_file_per_person_and_cleans_up_after_itself()
	{
		_gateway.Enter("2");
		_notifier.Topics.Clear();
		await StartAsync();
		Assert.Equal(["voice"], _notifier.Topics);
		_time.Advance(10);
		_gateway.Say("1", ssrc: 1);
		_gateway.Say("2", ssrc: 2);
		_time.Advance(5);
		_gateway.Say("1", ssrc: 3);
		_time.Advance(5);

		Assert.False((await _controller.StopAsync(CancellationToken.None)).IsError);

		var recording = await FinishedAsync();
		Assert.Equal((VoiceRecordingStatus.Ready, VoiceRecordingEndReason.Manual), (recording.Status, recording.EndReason));
		Assert.Equal(recording.StartedAtUtc.AddSeconds(20), recording.EndedAtUtc);
		Assert.False(recording.HasQualityIssues);
		var speakers = await _db.VoiceSpeakers.AsNoTracking().ToDictionaryAsync(speaker => speaker.DiscordId, speaker => speaker.Id);
		var tracks = await _db.VoiceTracks.AsNoTracking().ToListAsync();
		Assert.Equal(2, tracks.Count);
		Assert.All(tracks, track => Assert.Equal(20_000, track.DurationMs));
		Assert.Equal([9980, 10000, 14980, 15000], tracks.Single(track => track.SpeakerId == speakers["1"]).Speech);
		Assert.Equal([9980, 10000], tracks.Single(track => track.SpeakerId == speakers["2"]).Speech);
		Assert.Equal(tracks.Select(track => track.ObjectKey!).Order(), _storage.Objects.Keys.Order());
		Assert.Equal(["join", "post", "leave", "edit"], _gateway.Log);
	}

	[Fact]
	public async Task Keeps_nothing_heard_before_the_notice()
	{
		_gateway.BeforePost = () => _gateway.Say("1");
		await StartAsync();
		_time.Advance(5);

		await _controller.StopAsync(CancellationToken.None);

		await FinishedAsync();
		Assert.Empty(await _db.VoiceTracks.ToListAsync());
	}

	[Fact]
	public async Task Does_not_record_when_the_notice_cannot_be_posted()
	{
		_gateway.AcceptsMessages = false;

		var started = await _controller.StartAsync(Channel, Guid.NewGuid(), CancellationToken.None);

		Assert.Equal(VoiceErrors.NoticeRejected.Code, started.FirstError.Code);
		Assert.Equal(["join", "post", "leave"], _gateway.Log);
		Assert.Empty(await _db.VoiceRecordings.ToListAsync());
	}

	[Fact]
	public async Task Records_one_channel_at_a_time()
	{
		await StartAsync();

		var second = await _controller.StartAsync(Channel, Guid.NewGuid(), CancellationToken.None);

		Assert.Equal(VoiceErrors.AlreadyRecording("Mecz").Description, second.FirstError.Description);
	}

	[Fact]
	public async Task Does_not_start_without_room_and_says_why()
	{
		_db.VoiceTracks.Add(new VoiceTrack { Id = Guid.NewGuid(), RecordingId = Guid.NewGuid(), SizeBytes = 1024 * 1024 });
		await _db.SaveChangesAsync();

		var started = await _controller.StartAsync(Channel, Guid.NewGuid(), CancellationToken.None);

		Assert.Equal(VoiceErrors.StorageFull.Code, started.FirstError.Code);
		Assert.Equal(VoiceErrors.StorageFull.Description, _controller.Problem);
		Assert.Empty(_gateway.Log);
	}

	[Fact]
	public async Task Bots_are_not_recorded()
	{
		_gateway.Enter("77", isBot: true);
		await StartAsync();
		_time.Advance(5);
		_gateway.Say("77");

		await _controller.StopAsync(CancellationToken.None);

		await FinishedAsync();
		Assert.Empty(await _db.VoiceTracks.ToListAsync());
	}

	[Fact]
	public async Task Somebody_who_spoke_but_was_not_heard_is_a_quality_issue()
	{
		await StartAsync();
		_gateway.Session!.Speakers = ["1"];
		_time.Advance(5);

		await _controller.StopAsync(CancellationToken.None);

		Assert.True((await FinishedAsync()).HasQualityIssues);
	}

	[Fact]
	public async Task Ends_by_itself_after_two_minutes_on_an_empty_channel()
	{
		await StartAsync();
		_gateway.Roster.Move("1", null);
		await _controller.TickAsync(CancellationToken.None);
		_time.Advance(119);
		await _controller.TickAsync(CancellationToken.None);
		Assert.NotNull(_controller.RecordingId);

		_time.Advance(1);
		await _controller.TickAsync(CancellationToken.None);

		Assert.Null(_controller.RecordingId);
		Assert.Equal(VoiceRecordingEndReason.ChannelEmpty, (await FinishedAsync()).EndReason);
	}

	[Fact]
	public async Task Ends_when_somebody_removes_the_bot()
	{
		await StartAsync();
		_gateway.Roster.Move(_gateway.BotId, null);

		await _controller.TickAsync(CancellationToken.None);

		Assert.Equal(VoiceRecordingEndReason.Kicked, (await FinishedAsync()).EndReason);
	}

	[Fact]
	public async Task Returns_to_the_same_recording_after_losing_the_voice_server()
	{
		var id = await StartAsync();
		_time.Advance(5);
		_gateway.Session!.Close(4006);
		await _controller.TickAsync(CancellationToken.None);
		_time.Advance(1);
		await _controller.TickAsync(CancellationToken.None);
		Assert.Single(_gateway.Log, "join");

		_time.Advance(1);
		await _controller.TickAsync(CancellationToken.None);

		Assert.Equal(2, _gateway.Log.Count(entry => entry == "join"));
		Assert.Equal(id, _controller.RecordingId);
		await _controller.StopAsync(CancellationToken.None);
		Assert.Equal([5000, 7000], (await FinishedAsync()).Gaps);
	}

	[Fact]
	public async Task Gives_up_after_five_failed_returns()
	{
		await StartAsync();
		_gateway.JoinError = VoiceErrors.NoVoiceConnection;
		_gateway.Session!.Close(4009);

		for (var i = 0; i < 8; i++)
		{
			await _controller.TickAsync(CancellationToken.None);
			_time.Advance(30);
		}

		Assert.Equal(1 + RecordingRules.RejoinDelays.Count, _gateway.Log.Count(entry => entry == "join"));
		Assert.Equal(VoiceRecordingEndReason.Error, (await FinishedAsync()).EndReason);
		Assert.Equal(VoiceErrors.NoVoiceConnection.Description, _controller.Problem);
	}

	[Fact]
	public async Task Says_that_the_bot_needs_an_update_when_discord_refuses_its_version()
	{
		await StartAsync();
		_gateway.Session!.Close(4017);

		await _controller.TickAsync(CancellationToken.None);

		Assert.Equal("Trzeba zaktualizować bota.", _controller.Problem);
		Assert.Equal(VoiceRecordingEndReason.Error, (await FinishedAsync()).EndReason);
	}

	[Fact]
	public async Task Joins_again_once_when_it_cannot_decrypt_what_it_hears()
	{
		await StartAsync();
		_gateway.Session!.Unusable = 100;
		_time.Advance(30);
		await _controller.TickAsync(CancellationToken.None);
		await _controller.TickAsync(CancellationToken.None);
		Assert.Equal(2, _gateway.Log.Count(entry => entry == "join"));

		_gateway.Session!.Unusable = 100;
		_time.Advance(30);
		await _controller.TickAsync(CancellationToken.None);
		await _controller.TickAsync(CancellationToken.None);

		Assert.Equal(2, _gateway.Log.Count(entry => entry == "join"));
		await _controller.StopAsync(CancellationToken.None);
		Assert.True((await FinishedAsync()).HasQualityIssues);
	}

	[Fact]
	public async Task Goes_on_in_the_same_file_after_a_restart()
	{
		var id = await StartAsync();
		_time.Advance(5);
		_gateway.Say("1");
		_time.Advance(5);
		await RestartAsync(downSeconds: 20);

		Assert.Equal(id, _controller.RecordingId);
		await _controller.TickAsync(CancellationToken.None);
		_time.Advance(5);
		_gateway.Say("1", ssrc: 2);
		_time.Advance(5);
		await _controller.StopAsync(CancellationToken.None);

		var recording = await FinishedAsync();
		var track = Assert.Single(await _db.VoiceTracks.AsNoTracking().ToListAsync());
		Assert.Equal([10_000, 30_000], recording.Gaps);
		Assert.Equal([4980, 5000, 34_980, 35_000], track.Speech);
		Assert.Equal((40_000, 2), (track.DurationMs, track.Packets));
		Assert.Equal([track.ObjectKey!], _storage.Objects.Keys);
	}

	[Fact]
	public async Task Puts_together_what_was_stored_after_a_long_break()
	{
		await StartAsync();
		_time.Advance(5);
		_gateway.Say("1");
		_time.Advance(5);

		await RestartAsync(downSeconds: 600);

		Assert.Null(_controller.RecordingId);
		var recording = await FinishedAsync();
		Assert.Equal((VoiceRecordingStatus.Ready, VoiceRecordingEndReason.Error), (recording.Status, recording.EndReason));
		Assert.Equal(10_000, Assert.Single(await _db.VoiceTracks.AsNoTracking().ToListAsync()).DurationMs);
	}

	[Fact]
	public async Task Links_the_nearest_game()
	{
		var game = new Event { Id = Guid.NewGuid(), Title = "Mecz", Type = EventType.Match, StartsAtUtc = _time.UtcNow.AddMinutes(20) };
		_db.Events.Add(game);
		await _db.SaveChangesAsync();

		await StartAsync();

		Assert.Equal(game.Id, (await _db.VoiceRecordings.AsNoTracking().SingleAsync()).EventId);
	}

	#endregion

	#region Private Methods

	private RecordingController Create()
	{
		var scopes = new ServiceCollection().AddScoped<IApplicationDbContext>(_ => _db.CreateSibling()).BuildServiceProvider()
			.GetRequiredService<IServiceScopeFactory>();
		var controller = new RecordingController(
			_gateway, new RecordingStore(scopes), new RecordingFinalizer(_storage, new TestStorageOwnership(), scopes), _storage,
			_notifier, new VoiceRecordingSettings { TeamLimitMb = 1 }, _time, NullLogger.Instance);
		_finalizers.Add(controller.FinalizeLoopAsync(_stop.Token));

		return controller;
	}

	private async Task<Guid> StartAsync()
	{
		var started = await _controller.StartAsync(Channel, Guid.NewGuid(), CancellationToken.None);
		Assert.False(started.IsError);

		return started.Value;
	}

	private async Task RestartAsync(double downSeconds)
	{
		await _controller.SuspendAsync(CancellationToken.None);
		_time.Advance(downSeconds);
		_controller = Create();
		await _controller.RecoverAsync(CancellationToken.None);
	}

	/// <summary>Waits until the background work on the only recording is over.</summary>
	private async Task<VoiceRecording> FinishedAsync()
	{
		for (var i = 0; i < 200; i++)
		{
			var recording = await _db.VoiceRecordings.AsNoTracking().SingleAsync();
			if (recording.Status is VoiceRecordingStatus.Ready or VoiceRecordingStatus.Failed)
			{
				return recording;
			}

			await Task.Delay(50);
		}

		throw new TimeoutException("Nagranie nie zostało złożone.");
	}

	#endregion
}
