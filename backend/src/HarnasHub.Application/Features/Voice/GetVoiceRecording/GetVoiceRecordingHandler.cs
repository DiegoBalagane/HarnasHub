#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Application.Features.Voice.GetVoiceRecording;

/// <summary>Handles <see cref="GetVoiceRecordingQuery"/>.</summary>
public class GetVoiceRecordingHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IFileStorage fileStorage,
	IOptions<VoiceRecordingSettings> settings)
	: IRequestHandler<GetVoiceRecordingQuery, ErrorOr<VoiceRecordingDetailsDto>>
{
	#region Public Fields

	/// <summary>How long a signed address works.</summary>
	public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(2);

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<VoiceRecordingDetailsDto>> Handle(GetVoiceRecordingQuery request, CancellationToken cancellationToken)
	{
		var recording = await dbContext.VoiceRecordings.AsNoTracking()
			.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
		if (recording is null)
		{
			return VoiceErrors.RecordingNotFound;
		}

		var naming = await VoiceNaming.LoadAsync(dbContext, cancellationToken);
		var summary = (await VoiceRecordingMapping.ToDtosAsync(
			dbContext, [recording], naming, settings.Value.RetentionDays, cancellationToken))[0];
		var tracks = await dbContext.VoiceTracks.AsNoTracking()
			.Where(t => t.RecordingId == recording.Id)
			.ToListAsync(cancellationToken);
		var speakerIds = tracks.Select(t => t.SpeakerId).ToList();
		var speakers = await dbContext.VoiceSpeakers.AsNoTracking()
			.Where(s => speakerIds.Contains(s.Id))
			.ToDictionaryAsync(s => s.Id, cancellationToken);
		var myDiscordId = await dbContext.Users.AsNoTracking()
			.Where(u => u.Id == currentUser.UserId)
			.Select(u => u.DiscordId)
			.FirstOrDefaultAsync(cancellationToken);
		var expiresAtUtc = DateTime.UtcNow.Add(LinkLifetime);

		var result = new List<VoiceTrackDto>(tracks.Count);
		foreach (var track in tracks)
		{
			var speaker = speakers[track.SpeakerId];
			var identity = naming.Resolve(speaker, track);
			var url = track.ObjectKey is { } key && fileStorage.IsConfigured
				? await fileStorage.CreatePresignedDownloadUrlAsync(key, LinkLifetime, cancellationToken)
				: null;
			result.Add(new VoiceTrackDto(
				track.Id,
				speaker.Id,
				identity.Name,
				speaker.DiscordName,
				identity.UserId,
				identity.IsUnknown,
				track.UserId is not null || track.Alias is not null,
				speaker.UserId is not null || speaker.Alias is not null,
				!string.IsNullOrEmpty(myDiscordId) && speaker.DiscordId == myDiscordId,
				url,
				url is null ? null : expiresAtUtc,
				track.DurationMs,
				track.Speech));
		}

		return new VoiceRecordingDetailsDto(
			summary, recording.Gaps, [.. result.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(t => t.Id)]);
	}

	#endregion
}
