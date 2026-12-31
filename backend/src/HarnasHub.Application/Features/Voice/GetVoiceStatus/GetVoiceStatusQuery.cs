using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;

namespace HarnasHub.Application.Features.Voice.GetVoiceStatus;

/// <summary>Asks what the recording bot is doing.</summary>
public record GetVoiceStatusQuery : IRequest<ErrorOr<VoiceStatusDto>>;

/// <summary>State for the recording screens. <paramref name="Problem"/> is filled for the staff only;
/// <paramref name="HasRecordings"/> keeps old recordings reachable after the bot is turned off.</summary>
public record VoiceStatusDto(
	bool IsConfigured,
	bool IsConnected,
	string? Problem,
	LiveVoiceRecordingDto? Recording,
	IReadOnlyList<VoiceChannelInfo> Channels,
	bool HasRecordings);

/// <summary>The recording running right now.</summary>
public record LiveVoiceRecordingDto(Guid Id, string ChannelName, DateTime StartedAtUtc);
