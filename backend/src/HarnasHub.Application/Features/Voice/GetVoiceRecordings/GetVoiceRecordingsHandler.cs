#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Querying;
using HarnasHub.Application.Common.Time;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Application.Features.Voice.GetVoiceRecordings;

/// <summary>Handles <see cref="GetVoiceRecordingsQuery"/>. A recording belongs to a match when it was pinned to it, or its
/// calendar event has the same opponent on the same day (team time).</summary>
public class GetVoiceRecordingsHandler(IApplicationDbContext dbContext, IOptions<VoiceRecordingSettings> settings)
	: IRequestHandler<GetVoiceRecordingsQuery, ErrorOr<IReadOnlyList<VoiceRecordingDto>>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<IReadOnlyList<VoiceRecordingDto>>> Handle(
		GetVoiceRecordingsQuery request, CancellationToken cancellationToken)
	{
		IQueryable<VoiceRecording> query = dbContext.VoiceRecordings.AsNoTracking();

		if (request.MatchResultId is { } matchId)
		{
			var match = await dbContext.MatchResults.AsNoTracking()
				.Where(m => m.Id == matchId)
				.Select(m => new { m.Opponent, m.PlayedAtUtc })
				.FirstOrDefaultAsync(cancellationToken);
			if (match is null)
			{
				return VoiceErrors.UnknownMatch;
			}

			var eventIds = await EventsOfAsync(match.Opponent, match.PlayedAtUtc, cancellationToken);
			query = query.Where(r => r.LinkedMatchIds.Contains(matchId) || (r.EventId != null && eventIds.Contains(r.EventId.Value)));
		}

		var recordings = await query
			.OrderByDescending(r => r.StartedAtUtc)
			.Page(request.Limit, request.Offset, ListLimits.VoiceRecordings)
			.ToListAsync(cancellationToken);
		var naming = await VoiceNaming.LoadAsync(dbContext, cancellationToken);

		return ErrorOrFactory.From(await VoiceRecordingMapping.ToDtosAsync(
			dbContext, recordings, naming, settings.Value.RetentionDays, cancellationToken));
	}

	#endregion

	#region Private Methods

	/// <summary>Calendar events against this opponent on the day the match was played.</summary>
	private async Task<List<Guid>> EventsOfAsync(string opponent, DateTime playedAtUtc, CancellationToken cancellationToken)
	{
		var day = TeamTime.ToLocal(playedAtUtc).Date;
		var (from, to) = (TeamTime.ToUtc(day), TeamTime.ToUtc(day.AddDays(1)));
		var events = await dbContext.Events.AsNoTracking()
			.Where(e => e.StartsAtUtc >= from && e.StartsAtUtc < to && e.Opponent != null)
			.Select(e => new { e.Id, e.Opponent })
			.ToListAsync(cancellationToken);

		return [.. events
			.Where(e => string.Equals(e.Opponent!.Trim(), opponent.Trim(), StringComparison.OrdinalIgnoreCase))
			.Select(e => e.Id)];
	}

	#endregion
}
