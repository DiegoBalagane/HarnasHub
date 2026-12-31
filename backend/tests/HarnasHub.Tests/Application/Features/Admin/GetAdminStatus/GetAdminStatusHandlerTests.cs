using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Admin.GetAdminStatus;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Admin.GetAdminStatus;

public class GetAdminStatusHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_report_everything_configured()
	{
		var handler = CreateHandler(true, true, true, true, true);

		var result = await handler.Handle(new GetAdminStatusQuery(), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal(new AdminStatusDto(true, true, true, true, true, new DiscordChannelsStatusDto(true, true, true, true), VoiceRecording: BotOff), result.Value);
	}

	[Fact]
	public async Task Should_report_everything_missing()
	{
		var handler = CreateHandler(false, false, false, false, false);

		var result = await handler.Handle(new GetAdminStatusQuery(), CancellationToken.None);

		Assert.Equal(new AdminStatusDto(false, false, false, false, false, new DiscordChannelsStatusDto(false, false, false, false), VoiceRecording: BotOff), result.Value);
	}

	[Fact]
	public async Task Should_map_each_flag_to_its_own_integration()
	{
		var handler = CreateHandler(true, false, true, false, true);

		var result = await handler.Handle(new GetAdminStatusQuery(), CancellationToken.None);

		Assert.True(result.Value.FaceitApiKeyConfigured);
		Assert.False(result.Value.FaceitDownloadsTokenConfigured);
		Assert.True(result.Value.S3Configured);
		Assert.False(result.Value.DiscordWebhookConfigured);
		Assert.True(result.Value.FrontendBaseUrlConfigured);
	}

	[Fact]
	public async Task Should_report_each_discord_channel_separately()
	{
		var handler = new GetAdminStatusHandler(
			new TestFaceitClient(false), new TestFaceitDemoDownloader(false), new TestFileStorage(false),
			new StubIntegrationSettings(true, false, DiscordChannel.MatchSchedule, DiscordChannel.OpponentScouting),
			new TestStorageOwnership(), new TestVoiceRecorder(), TestApplicationDbContext.Create());

		var result = await handler.Handle(new GetAdminStatusQuery(), CancellationToken.None);

		Assert.Equal(new DiscordChannelsStatusDto(false, true, false, true), result.Value.DiscordChannels);
	}

	[Fact]
	public async Task Should_describe_the_recording_bot_and_its_newest_recording()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var startedAt = new DateTime(2026, 12, 30, 18, 0, 0, DateTimeKind.Utc);
		var newest = new VoiceRecording
		{
			Id = Guid.NewGuid(),
			StartedAtUtc = startedAt,
			EndedAtUtc = startedAt.AddHours(2),
			Status = VoiceRecordingStatus.Ready,
			EndReason = VoiceRecordingEndReason.ChannelEmpty,
			HasQualityIssues = true
		};
		dbContext.VoiceRecordings.AddRange(newest, new VoiceRecording { Id = Guid.NewGuid(), StartedAtUtc = startedAt.AddDays(-1) });
		dbContext.VoiceTracks.AddRange(
			new VoiceTrack { Id = Guid.NewGuid(), RecordingId = newest.Id, SpeakerId = Guid.NewGuid(), Packets = 100, LostPackets = 10 },
			new VoiceTrack { Id = Guid.NewGuid(), RecordingId = newest.Id, SpeakerId = Guid.NewGuid(), Packets = 200, LostPackets = 5 });
		await dbContext.SaveChangesAsync(CancellationToken.None);
		var recorder = new TestVoiceRecorder { Status = new VoiceRecorderStatus(true, true, null, "Powód", []) };
		var handler = new GetAdminStatusHandler(
			new TestFaceitClient(false), new TestFaceitDemoDownloader(false), new TestFileStorage(false),
			new StubIntegrationSettings(false, false), new TestStorageOwnership(), recorder, dbContext);

		var result = await handler.Handle(new GetAdminStatusQuery(), CancellationToken.None);

		Assert.Equal(
			new VoiceRecordingStatusDto(true, true, "Powód", new LastVoiceRecordingDto(
				startedAt, startedAt.AddHours(2), VoiceRecordingStatus.Ready, VoiceRecordingEndReason.ChannelEmpty, 2, 300, 15, true)),
			result.Value.VoiceRecording);
	}

	#endregion

	#region Private Methods

	private static VoiceRecordingStatusDto BotOff => new(false, false, null);

	private static GetAdminStatusHandler CreateHandler(bool faceit, bool downloads, bool s3, bool discord, bool frontend) =>
		new(
			new TestFaceitClient(faceit),
			new TestFaceitDemoDownloader(downloads),
			new TestFileStorage(s3),
			new StubIntegrationSettings(discord, frontend, discord ? Enum.GetValues<DiscordChannel>() : []),
			new TestStorageOwnership(), new TestVoiceRecorder(), TestApplicationDbContext.Create());

	#endregion

	private sealed class StubIntegrationSettings(bool discord, bool frontend, params DiscordChannel[] channels) : IIntegrationSettings
	{
		public bool IsDiscordWebhookConfigured { get; } = discord;

		public bool IsFrontendBaseUrlConfigured { get; } = frontend;

		public bool IsSteamOpenIdConfigured => false;

		public bool IsDiscordChannelConfigured(DiscordChannel channel) => channels.Contains(channel);
	}
}
