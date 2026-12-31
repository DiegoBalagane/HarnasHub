using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Admin.GetAdminStatus;

/// <summary>Returns which optional integrations are configured on this deployment (Manager only, enforced by the endpoint).</summary>
public record GetAdminStatusQuery : IRequest<ErrorOr<AdminStatusDto>>;

/// <summary>Configuration presence flags only — never the secret values.</summary>
public record AdminStatusDto(
	bool FaceitApiKeyConfigured,
	bool FaceitDownloadsTokenConfigured,
	bool S3Configured,
	bool DiscordWebhookConfigured,
	bool FrontendBaseUrlConfigured,
	DiscordChannelsStatusDto DiscordChannels,
	bool SteamOpenIdConfigured = false,
	StorageOwnershipState StorageOwnership = StorageOwnershipState.Owned,
	VoiceRecordingStatusDto? VoiceRecording = null);

/// <summary>Per-channel Discord webhook flags (true when the channel has its own webhook or the <c>Discord:WebhookUrl</c> fallback).</summary>
public record DiscordChannelsStatusDto(bool Announcements, bool MatchSchedule, bool DemoReview, bool OpponentScouting);

/// <summary>State of the recording bot; <paramref name="Problem"/> says in plain words why it cannot record.</summary>
public record VoiceRecordingStatusDto(bool IsConfigured, bool IsConnected, string? Problem, LastVoiceRecordingDto? LastRecording = null);

/// <summary>How the newest voice recording went.</summary>
public record LastVoiceRecordingDto(
	DateTime StartedAtUtc,
	DateTime? EndedAtUtc,
	VoiceRecordingStatus Status,
	VoiceRecordingEndReason? EndReason,
	int People,
	int Packets,
	int LostPackets,
	bool HasQualityIssues);
