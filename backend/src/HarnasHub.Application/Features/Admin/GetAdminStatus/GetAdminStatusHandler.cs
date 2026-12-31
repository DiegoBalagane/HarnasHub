using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Admin.GetAdminStatus;

/// <summary>Handles <see cref="GetAdminStatusQuery"/> by collecting configuration flags from the integration abstractions
/// and the result of the newest voice recording.</summary>
public class GetAdminStatusHandler(
	IFaceitClient faceitClient,
	IFaceitDemoDownloader demoDownloader,
	IFileStorage fileStorage,
	IIntegrationSettings integrationSettings,
	IStorageOwnership storageOwnership,
	IVoiceRecorder voiceRecorder,
	IApplicationDbContext dbContext)
	: IRequestHandler<GetAdminStatusQuery, ErrorOr<AdminStatusDto>>
{
	#region Public Methods

	public async Task<ErrorOr<AdminStatusDto>> Handle(GetAdminStatusQuery request, CancellationToken cancellationToken)
	{
		var ownershipState = await storageOwnership.CheckAsync(cancellationToken);
		var status = new AdminStatusDto(
			faceitClient.IsConfigured,
			demoDownloader.IsConfigured,
			fileStorage.IsConfigured,
			integrationSettings.IsDiscordWebhookConfigured,
			integrationSettings.IsFrontendBaseUrlConfigured,
			new DiscordChannelsStatusDto(
				integrationSettings.IsDiscordChannelConfigured(DiscordChannel.Announcements),
				integrationSettings.IsDiscordChannelConfigured(DiscordChannel.MatchSchedule),
				integrationSettings.IsDiscordChannelConfigured(DiscordChannel.DemoReview),
				integrationSettings.IsDiscordChannelConfigured(DiscordChannel.OpponentScouting)),
			integrationSettings.IsSteamOpenIdConfigured,
			ownershipState,
			await VoiceRecordingAsync(cancellationToken));

		return status;
	}

	#endregion

	#region Private Methods

	private async Task<VoiceRecordingStatusDto> VoiceRecordingAsync(CancellationToken cancellationToken)
	{
		var recorder = voiceRecorder.Status;
		var recording = await dbContext.VoiceRecordings.AsNoTracking()
			.OrderByDescending(r => r.StartedAtUtc)
			.FirstOrDefaultAsync(cancellationToken);
		if (recording is null)
		{
			return new VoiceRecordingStatusDto(recorder.IsConfigured, recorder.IsConnected, recorder.Problem);
		}

		var tracks = await dbContext.VoiceTracks.AsNoTracking()
			.Where(track => track.RecordingId == recording.Id)
			.Select(track => new { track.Packets, track.LostPackets })
			.ToListAsync(cancellationToken);

		return new VoiceRecordingStatusDto(recorder.IsConfigured, recorder.IsConnected, recorder.Problem, new LastVoiceRecordingDto(
			recording.StartedAtUtc,
			recording.EndedAtUtc,
			recording.Status,
			recording.EndReason,
			tracks.Count,
			tracks.Sum(track => track.Packets),
			tracks.Sum(track => track.LostPackets),
			recording.HasQualityIssues));
	}

	#endregion
}
