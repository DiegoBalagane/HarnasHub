#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Database side of the recording bot. Every call uses a context of its own.</summary>
internal sealed class RecordingStore(IServiceScopeFactory scopeFactory)
{
	#region Public Methods

	/// <summary>Bytes taken by all recordings, unfinished ones included.</summary>
	public Task<long> UsedBytesAsync(CancellationToken cancellationToken) =>
		RunAsync(db => db.VoiceTracks.SumAsync(track => track.SizeBytes, cancellationToken));

	/// <summary>The calendar game a recording started at <paramref name="startedAtUtc"/> belongs to.</summary>
	public Task<Event?> FindEventAsync(DateTime startedAtUtc, CancellationToken cancellationToken) =>
		RunAsync(async db =>
		{
			var (from, to) = (RecordingRules.EventsFrom(startedAtUtc), RecordingRules.EventsTo(startedAtUtc));
			var events = await db.Events.AsNoTracking()
				.Where(e => e.StartsAtUtc >= from && e.StartsAtUtc <= to)
				.ToListAsync(cancellationToken);

			return RecordingRules.PickEvent(events, startedAtUtc);
		});

	/// <summary>Adds a recording that has just started.</summary>
	public Task AddAsync(VoiceRecording recording, CancellationToken cancellationToken) =>
		RunAsync(async db =>
		{
			db.VoiceRecordings.Add(recording);
			return await db.SaveChangesAsync(cancellationToken);
		});

	/// <summary>Recordings that a restart left unfinished, newest first, with those that failed after
	/// <paramref name="failedAfterUtc"/> and still have stored sound to put together.</summary>
	public Task<List<VoiceRecording>> UnfinishedAsync(DateTime failedAfterUtc, CancellationToken cancellationToken) =>
		RunAsync(db => db.VoiceRecordings.AsNoTracking()
			.Where(r => r.Status == VoiceRecordingStatus.Recording || r.Status == VoiceRecordingStatus.Finalizing
				|| (r.Status == VoiceRecordingStatus.Failed && r.EndedAtUtc >= failedAfterUtc
					&& db.VoiceTracks.Any(track => track.RecordingId == r.Id && track.ObjectKey == null)))
			.OrderByDescending(r => r.StartedAtUtc)
			.ToListAsync(cancellationToken));

	/// <summary>Stored counters of a recording's tracks, with the Discord id of each person.</summary>
	public Task<List<TrackTotals>> TracksAsync(Guid recordingId, CancellationToken cancellationToken) =>
		RunAsync(db => db.VoiceTracks.AsNoTracking()
			.Where(track => track.RecordingId == recordingId)
			.Join(db.VoiceSpeakers, track => track.SpeakerId, speaker => speaker.Id,
				(track, speaker) => new TrackTotals(track.Id, speaker.DiscordId, track.Packets, track.LostPackets, track.SizeBytes))
			.ToListAsync(cancellationToken));

	/// <summary>Writes the current state of a running recording: new people and tracks, counters, gaps and until when
	/// everything is stored. The database ends up knowing every track in <paramref name="totals"/>.</summary>
	public Task SaveProgressAsync(
		ActiveRecording active, IReadOnlyList<TrackTotals> totals, Func<string, string?> nameOf, CancellationToken cancellationToken) =>
		RunAsync(async db =>
		{
			var recording = await db.VoiceRecordings.FirstAsync(r => r.Id == active.Id, cancellationToken);
			Apply(active, recording);

			var discordIds = totals.Select(total => total.DiscordId).ToList();
			var speakers = await db.VoiceSpeakers
				.Where(speaker => discordIds.Contains(speaker.DiscordId))
				.ToDictionaryAsync(speaker => speaker.DiscordId, cancellationToken);
			var tracks = await db.VoiceTracks
				.Where(track => track.RecordingId == active.Id)
				.ToDictionaryAsync(track => track.Id, cancellationToken);

			foreach (var total in totals)
			{
				if (!speakers.TryGetValue(total.DiscordId, out var speaker))
				{
					speaker = new VoiceSpeaker { Id = Guid.NewGuid(), DiscordId = total.DiscordId, DiscordName = total.DiscordId };
					db.VoiceSpeakers.Add(speaker);
				}

				speaker.DiscordName = nameOf(total.DiscordId) ?? speaker.DiscordName;

				if (!tracks.TryGetValue(total.Id, out var track))
				{
					track = new VoiceTrack { Id = total.Id, RecordingId = active.Id, SpeakerId = speaker.Id };
					db.VoiceTracks.Add(track);
				}

				track.Packets = total.Packets;
				track.LostPackets = total.Lost;
				track.SizeBytes = total.SizeBytes;
			}

			return await db.SaveChangesAsync(cancellationToken);
		});

	/// <summary>Marks a recording as over.</summary>
	public Task EndAsync(ActiveRecording active, RecordingEnd end, CancellationToken cancellationToken) =>
		RunAsync(async db =>
		{
			var recording = await db.VoiceRecordings.FirstAsync(r => r.Id == active.Id, cancellationToken);
			Apply(active, recording);
			Apply(end, recording);

			return await db.SaveChangesAsync(cancellationToken);
		});

	/// <summary>Marks a recording as over that nobody is making any more; it ends with the last sound stored.</summary>
	public Task EndAbandonedAsync(Guid recordingId, CancellationToken cancellationToken) =>
		RunAsync(async db =>
		{
			var recording = await db.VoiceRecordings.FirstAsync(r => r.Id == recordingId, cancellationToken);
			Apply(new RecordingEnd(VoiceRecordingEndReason.Error, recording.LastSegmentAtUtc ?? recording.StartedAtUtc), recording);

			return await db.SaveChangesAsync(cancellationToken);
		});

	/// <summary>Gives up on putting a recording together.</summary>
	public Task FailAsync(Guid recordingId, CancellationToken cancellationToken) =>
		RunAsync(async db =>
		{
			if (await db.VoiceRecordings.FirstOrDefaultAsync(r => r.Id == recordingId, cancellationToken) is { } recording)
			{
				recording.Status = VoiceRecordingStatus.Failed;
			}

			return await db.SaveChangesAsync(cancellationToken);
		});

	#endregion

	#region Private Methods

	private static void Apply(ActiveRecording active, VoiceRecording recording)
	{
		recording.Gaps = [.. active.Gaps];
		recording.HasQualityIssues = active.HasQualityIssues;
		recording.LastSegmentAtUtc = active.Uploader.StoredUntilUtc ?? recording.LastSegmentAtUtc;
	}

	private static void Apply(RecordingEnd end, VoiceRecording recording)
	{
		recording.Status = end.StorageFailed ? VoiceRecordingStatus.Failed : VoiceRecordingStatus.Finalizing;
		recording.EndReason = end.Reason;
		recording.EndedAtUtc = end.AtUtc;
	}

	private async Task<T> RunAsync<T>(Func<IApplicationDbContext, Task<T>> action)
	{
		await using var scope = scopeFactory.CreateAsyncScope();
		return await action(scope.ServiceProvider.GetRequiredService<IApplicationDbContext>());
	}

	#endregion
}
