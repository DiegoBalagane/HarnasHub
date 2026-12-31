#region Usings

using HarnasHub.Application.Common;
using HarnasHub.Application.Common.Time;
using HarnasHub.Application.Features.Voice.DeleteMyVoiceTracks;
using HarnasHub.Application.Features.Voice.DeleteVoiceRecording;
using HarnasHub.Application.Features.Voice.DeleteVoiceTrack;
using HarnasHub.Application.Features.Voice.GetVoiceRecording;
using HarnasHub.Application.Features.Voice.GetVoiceRecordings;
using HarnasHub.Application.Features.Voice.UpdateVoiceRecording;
using HarnasHub.Application.Features.Voice.UpdateVoiceSpeaker;
using HarnasHub.Application.Features.Voice.UpdateVoiceTrack;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Options;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Voice;

/// <summary>Listening, naming and removing voice recordings.</summary>
public class VoiceHandlersTests
{
	#region Private Fields

	private static readonly DateTime Evening = TeamTime.ToUtc(new DateTime(2026, 6, 10, 20, 0, 0));
	private static readonly IOptions<VoiceRecordingSettings> Settings = Options.Create(new VoiceRecordingSettings());

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();
	private readonly TestRealtimeNotifier _notifier = new();
	private readonly User _player = new() { Id = Guid.NewGuid(), DiscordId = "10", DisplayName = "Ala", InGameNickname = "ala1", AccessLevel = AccessLevel.Player };
	private readonly User _other = new() { Id = Guid.NewGuid(), DiscordId = "20", DisplayName = "Bartek", AccessLevel = AccessLevel.Player };

	#endregion

	#region Constructors

	public VoiceHandlersTests()
	{
		_db.Users.AddRange(_player, _other);
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_match_shows_recordings_pinned_to_it_or_made_at_its_event()
	{
		var match = new MatchResult { Id = Guid.NewGuid(), Opponent = "Orły", PlayedAtUtc = Evening.AddHours(1) };
		var sameDay = new Event { Id = Guid.NewGuid(), Opponent = "orły ", StartsAtUtc = Evening };
		var dayLater = new Event { Id = Guid.NewGuid(), Opponent = "Orły", StartsAtUtc = Evening.AddDays(1) };
		_db.MatchResults.Add(match);
		_db.Events.AddRange(sameDay, dayLater);
		var byEvent = Recording(sameDay.Id);
		var pinned = Recording();
		pinned.LinkedMatchIds = [match.Id];
		Recording(dayLater.Id);
		Recording();
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new GetVoiceRecordingsHandler(_db, Settings)
			.Handle(new GetVoiceRecordingsQuery(match.Id, null, null), CancellationToken.None);

		Assert.Equal(new[] { byEvent.Id, pinned.Id }.Order(), result.Value.Select(r => r.Id).Order());
	}

	[Fact]
	public async Task The_first_set_choice_names_a_voice()
	{
		var recording = Recording();
		var account = Track(recording, Speaker("10"));
		var unknown = Track(recording, Speaker("99", discordName: "gość"));
		var always = Speaker("98", discordName: "x");
		always.UserId = _other.Id;
		Track(recording, always);
		var chosen = Track(recording, Speaker("20"));
		chosen.Alias = "Kolega";
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await Details(recording.Id, _player);

		var byId = result.Value.Tracks.ToDictionary(t => t.Id);
		Assert.Equal("ala1", byId[account.Id].Name);
		Assert.True(byId[account.Id].IsMine);
		Assert.Equal("gość", byId[unknown.Id].Name);
		Assert.True(byId[unknown.Id].IsUnknown);
		Assert.Contains(result.Value.Tracks, t => t.Name == "Bartek" && t.HasSpeakerChoice);
		Assert.Equal("Kolega", byId[chosen.Id].Name);
		Assert.True(byId[chosen.Id].HasOwnChoice);
		Assert.NotNull(byId[chosen.Id].Url);
	}

	[Fact]
	public async Task Always_renames_every_recording_and_only_here_one_track()
	{
		var speaker = Speaker("99", discordName: "gość");
		var first = Recording();
		var second = Recording();
		var firstTrack = Track(first, speaker);
		Track(second, speaker);
		await _db.SaveChangesAsync(CancellationToken.None);

		await new UpdateVoiceSpeakerHandler(_db, _notifier)
			.Handle(new UpdateVoiceSpeakerCommand(speaker.Id, _other.Id, null), CancellationToken.None);
		await new UpdateVoiceTrackHandler(_db, _notifier)
			.Handle(new UpdateVoiceTrackCommand(firstTrack.Id, null, " Zastępca "), CancellationToken.None);

		Assert.Equal("Zastępca", (await Details(first.Id, _player)).Value.Tracks.Single().Name);
		Assert.Equal("Bartek", (await Details(second.Id, _player)).Value.Tracks.Single().Name);
	}

	[Fact]
	public async Task A_guest_account_cannot_be_chosen()
	{
		var guest = new User { Id = Guid.NewGuid(), DiscordId = "30", DisplayName = "G", AccessLevel = AccessLevel.Guest };
		_db.Users.Add(guest);
		var speaker = Speaker("99");
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new UpdateVoiceSpeakerHandler(_db, _notifier)
			.Handle(new UpdateVoiceSpeakerCommand(speaker.Id, guest.Id, null), CancellationToken.None);

		Assert.Equal("UserId", result.FirstError.Code);
	}

	[Fact]
	public async Task A_player_removes_only_their_own_voice_with_its_file()
	{
		var recording = Recording();
		var mine = Track(recording, Speaker("10"));
		var theirs = Track(recording, Speaker("20"));
		await _db.SaveChangesAsync(CancellationToken.None);
		var handler = DeleteTrackHandler(new TestCurrentUserService(_player.Id));

		var refused = await handler.Handle(new DeleteVoiceTrackCommand(theirs.Id), CancellationToken.None);
		var removed = await handler.Handle(new DeleteVoiceTrackCommand(mine.Id), CancellationToken.None);

		Assert.Equal("Voice.NotYourTrack", refused.FirstError.Code);
		Assert.False(removed.IsError);
		Assert.DoesNotContain(mine.ObjectKey!, _storage.Objects.Keys);
		Assert.Contains(theirs.ObjectKey!, _storage.Objects.Keys);
		Assert.Equal(theirs.Id, Assert.Single(_db.VoiceTracks).Id);
	}

	[Fact]
	public async Task Removing_my_recordings_takes_the_files_from_every_recording()
	{
		var speaker = Speaker("10");
		var first = Track(Recording(), speaker);
		var second = Track(Recording(), speaker);
		var theirs = Track(Recording(), Speaker("20"));
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new DeleteMyVoiceTracksHandler(
				_db, new TestCurrentUserService(_player.Id), _storage, new TestStorageOwnership(), _notifier)
			.Handle(new DeleteMyVoiceTracksCommand(), CancellationToken.None);

		Assert.Equal(2, result.Value.Deleted);
		Assert.DoesNotContain(first.ObjectKey!, _storage.Objects.Keys);
		Assert.DoesNotContain(second.ObjectKey!, _storage.Objects.Keys);
		Assert.Contains(theirs.ObjectKey!, _storage.Objects.Keys);
	}

	[Fact]
	public async Task A_running_recording_cannot_be_removed()
	{
		var recording = Recording();
		recording.Status = VoiceRecordingStatus.Recording;
		await _db.SaveChangesAsync(CancellationToken.None);

		var result = await new DeleteVoiceRecordingHandler(_db, _storage, new TestStorageOwnership(), _notifier)
			.Handle(new DeleteVoiceRecordingCommand(recording.Id), CancellationToken.None);

		Assert.Equal("Voice.StillRecording", result.FirstError.Code);
		Assert.Single(_db.VoiceRecordings);
	}

	[Fact]
	public async Task Kept_recordings_have_no_expiry_and_pinning_needs_a_real_match()
	{
		var recording = Recording();
		await _db.SaveChangesAsync(CancellationToken.None);
		var handler = new UpdateVoiceRecordingHandler(_db, _notifier);

		var unknown = await handler.Handle(
			new UpdateVoiceRecordingCommand(recording.Id, null, [Guid.NewGuid()]), CancellationToken.None);
		await handler.Handle(new UpdateVoiceRecordingCommand(recording.Id, true, null), CancellationToken.None);

		Assert.Equal("LinkedMatchIds", unknown.FirstError.Code);
		Assert.Null((await Details(recording.Id, _player)).Value.Recording.ExpiresAtUtc);
	}

	#endregion

	#region Private Methods

	private VoiceRecording Recording(Guid? eventId = null)
	{
		var recording = new VoiceRecording
		{
			Id = Guid.NewGuid(),
			ChannelName = "Mecz",
			EventId = eventId,
			Status = VoiceRecordingStatus.Ready,
			StartedAtUtc = Evening,
			EndedAtUtc = Evening.AddHours(1)
		};
		_db.VoiceRecordings.Add(recording);
		return recording;
	}

	private VoiceSpeaker Speaker(string discordId, string discordName = "name")
	{
		var speaker = new VoiceSpeaker { Id = Guid.NewGuid(), DiscordId = discordId, DiscordName = discordName };
		_db.VoiceSpeakers.Add(speaker);
		return speaker;
	}

	private VoiceTrack Track(VoiceRecording recording, VoiceSpeaker speaker)
	{
		var id = Guid.NewGuid();
		var track = new VoiceTrack
		{
			Id = id,
			RecordingId = recording.Id,
			SpeakerId = speaker.Id,
			ObjectKey = StorageKeys.VoiceTrack(recording.Id, id)
		};
		_storage.Objects[track.ObjectKey] = [1];
		_db.VoiceTracks.Add(track);
		return track;
	}

	private Task<ErrorOr.ErrorOr<HarnasHub.Application.Features.Voice.Shared.VoiceRecordingDetailsDto>> Details(Guid id, User asUser) =>
		new GetVoiceRecordingHandler(_db, new TestCurrentUserService(asUser.Id), _storage, Settings)
			.Handle(new GetVoiceRecordingQuery(id), CancellationToken.None);

	private DeleteVoiceTrackHandler DeleteTrackHandler(TestCurrentUserService user) =>
		new(_db, user, _storage, new TestStorageOwnership(), _notifier);

	#endregion
}
