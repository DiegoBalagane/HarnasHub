using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>Builds the list view of recordings.</summary>
public static class VoiceRecordingMapping
{
	#region Public Methods

	/// <summary>Whether the bot is still writing or putting together the recording's files.</summary>
	public static bool IsBusy(VoiceRecording recording) =>
		recording.Status is VoiceRecordingStatus.Recording or VoiceRecordingStatus.Finalizing;

	/// <summary>Maps <paramref name="recordings"/>, keeping their order; the expiry matches the hourly cleanup.</summary>
	public static async Task<IReadOnlyList<VoiceRecordingDto>> ToDtosAsync(
		IApplicationDbContext dbContext,
		IReadOnlyList<VoiceRecording> recordings,
		VoiceNaming naming,
		int retentionDays,
		CancellationToken cancellationToken)
	{
		var ids = recordings.Select(r => r.Id).ToList();
		var eventIds = recordings.Where(r => r.EventId is not null).Select(r => r.EventId!.Value).ToList();
		var opponents = await dbContext.Events.AsNoTracking()
			.Where(e => eventIds.Contains(e.Id))
			.Select(e => new { e.Id, e.Opponent })
			.ToDictionaryAsync(e => e.Id, e => e.Opponent, cancellationToken);
		var tracks = await dbContext.VoiceTracks.AsNoTracking()
			.Where(t => ids.Contains(t.RecordingId))
			.ToListAsync(cancellationToken);
		var speakerIds = tracks.Select(t => t.SpeakerId).Distinct().ToList();
		var speakers = await dbContext.VoiceSpeakers.AsNoTracking()
			.Where(s => speakerIds.Contains(s.Id))
			.ToDictionaryAsync(s => s.Id, cancellationToken);
		var tracksByRecording = tracks.ToLookup(t => t.RecordingId);

		return
		[
			.. recordings.Select(r => new VoiceRecordingDto(
				r.Id,
				r.ChannelName,
				r.StartedAtUtc,
				r.EndedAtUtc,
				r.Status,
				r.EventId is { } eventId ? opponents.GetValueOrDefault(eventId) : null,
				r.KeepForever,
				r.KeepForever || IsBusy(r)
					? null
					: (r.EndedAtUtc ?? r.LastSegmentAtUtc ?? r.StartedAtUtc).AddDays(Math.Max(1, retentionDays)),
				r.HasQualityIssues,
				r.LinkedMatchIds,
				[.. tracksByRecording[r.Id].Select(t => naming.Resolve(speakers[t.SpeakerId], t).Name).Order(StringComparer.CurrentCultureIgnoreCase)]))
		];
	}

	#endregion
}
