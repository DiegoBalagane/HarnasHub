using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>A recording as shown in lists. <paramref name="ExpiresAtUtc"/> is null while it runs or when it is kept.</summary>
public record VoiceRecordingDto(
	Guid Id,
	string ChannelName,
	DateTime StartedAtUtc,
	DateTime? EndedAtUtc,
	VoiceRecordingStatus Status,
	string? Opponent,
	bool KeepForever,
	DateTime? ExpiresAtUtc,
	bool HasQualityIssues,
	IReadOnlyList<Guid> LinkedMatchIds,
	IReadOnlyList<string> People);

/// <summary>A recording with everything the player needs; <paramref name="Gaps"/> are pairs [startMs, endMs].</summary>
public record VoiceRecordingDetailsDto(VoiceRecordingDto Recording, IReadOnlyList<int> Gaps, IReadOnlyList<VoiceTrackDto> Tracks);

/// <summary>One person's sound. <paramref name="Url"/> is null until the file is put together;
/// <paramref name="Speech"/> are pairs [startMs, endMs].</summary>
public record VoiceTrackDto(
	Guid Id,
	Guid SpeakerId,
	string Name,
	string DiscordName,
	Guid? UserId,
	bool IsUnknown,
	bool HasOwnChoice,
	bool HasSpeakerChoice,
	bool IsMine,
	string? Url,
	DateTime? UrlExpiresAtUtc,
	int DurationMs,
	IReadOnlyList<int> Speech);
