using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Roster.Shared;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Roster.DeleteTeamMember;

/// <summary>
/// Handles <see cref="DeleteTeamMemberCommand"/>: permanently removes the account and everything that is only
/// his (availability, vacations, map pin, secondary roles, tasks assigned to him, recordings of his voice). Team artifacts he created —
/// match results, nade lineups, tactics, training materials, tasks he assigned to others — are left in place
/// with a dangling creator id, since none of them have a real database foreign key to <c>Users</c>.
/// </summary>
public class DeleteTeamMemberHandler(
	IApplicationDbContext dbContext,
	ICurrentUserService currentUser,
	IRealtimeNotifier realtimeNotifier,
	IFileStorage fileStorage,
	IStorageOwnership storageOwnership)
	: IRequestHandler<DeleteTeamMemberCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(DeleteTeamMemberCommand request, CancellationToken cancellationToken)
	{
		if (request.UserId == currentUser.UserId)
		{
			return RosterErrors.CannotDeleteOwnAccount;
		}

		var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

		if (user is null)
		{
			return RosterErrors.UserNotFound;
		}

		// First, because it is the only part that can fail halfway: files are gone before anything else changes.
		var voiceRemoval = await RemoveVoiceAsync(user, cancellationToken);
		if (voiceRemoval.IsError)
		{
			return voiceRemoval.Errors;
		}

		dbContext.Availabilities.RemoveRange(
			await dbContext.Availabilities.Where(a => a.UserId == request.UserId).ToListAsync(cancellationToken));
		dbContext.MapPositionAssignments.RemoveRange(
			await dbContext.MapPositionAssignments.Where(p => p.UserId == request.UserId).ToListAsync(cancellationToken));
		dbContext.PlayerAvailabilityDays.RemoveRange(
			await dbContext.PlayerAvailabilityDays.Where(d => d.UserId == request.UserId).ToListAsync(cancellationToken));
		dbContext.Vacations.RemoveRange(
			await dbContext.Vacations.Where(v => v.UserId == request.UserId).ToListAsync(cancellationToken));
		dbContext.UserSecondaryTeamRoles.RemoveRange(
			await dbContext.UserSecondaryTeamRoles.Where(r => r.UserId == request.UserId).ToListAsync(cancellationToken));
		dbContext.Tasks.RemoveRange(
			await dbContext.Tasks.Where(t => t.AssignedToUserId == request.UserId).ToListAsync(cancellationToken));

		// Match stat lines stay (a match's scoreboard keeps the demo nickname) but are unlinked from the account, so the
		// removed player no longer shows up in the leaderboard or personal-stat views.
		foreach (var stat in await dbContext.PlayerMatchStats.Where(s => s.UserId == request.UserId).ToListAsync(cancellationToken))
		{
			stat.UserId = null;
		}

		// Metrics are profiling data of this person, so unlike the scoreboard lines they are removed with the account.
		await RemoveMetricsAsync(user, cancellationToken);

		dbContext.MatchInsightRatings.RemoveRange(
			await dbContext.MatchInsightRatings.Where(r => r.RatedByUserId == request.UserId).ToListAsync(cancellationToken));

		await RemoveMembershipTracesAsync(request.UserId, cancellationToken);

		dbContext.Users.Remove(user);
		await dbContext.SaveChangesAsync(cancellationToken);

		await realtimeNotifier.NotifyAsync("roster", cancellationToken);
		await realtimeNotifier.NotifyAsync("availability-week", cancellationToken);
		await realtimeNotifier.NotifyAsync("map-strategy", cancellationToken);
		await realtimeNotifier.NotifyAsync("tasks", cancellationToken);
		await realtimeNotifier.NotifyAsync("dashboard", cancellationToken);
		await realtimeNotifier.NotifyAsync("voice", cancellationToken);

		return Result.Success;
	}

	#endregion

	#region Private Methods

	/// <summary>Removes everything recorded from his Discord account, and his name from voices that came from other accounts.</summary>
	private async Task<ErrorOr<Success>> RemoveVoiceAsync(User user, CancellationToken cancellationToken)
	{
		var speaker = user.DiscordId is null
			? null
			: await dbContext.VoiceSpeakers.FirstOrDefaultAsync(s => s.DiscordId == user.DiscordId, cancellationToken);
		if (speaker is not null)
		{
			var tracks = await dbContext.VoiceTracks.Where(t => t.SpeakerId == speaker.Id).ToListAsync(cancellationToken);
			var recordingIds = tracks.Select(t => t.RecordingId).ToList();
			if (await dbContext.VoiceRecordings.AnyAsync(r => recordingIds.Contains(r.Id)
				&& (r.Status == VoiceRecordingStatus.Recording || r.Status == VoiceRecordingStatus.Finalizing), cancellationToken))
			{
				return VoiceErrors.StillRecording;
			}

			var deletion = await VoiceFiles.DeleteAsync(fileStorage, storageOwnership, tracks, cancellationToken);
			if (deletion.IsError)
			{
				return deletion.Errors;
			}

			dbContext.VoiceTracks.RemoveRange(tracks);
			dbContext.VoiceSpeakers.Remove(speaker);
		}

		foreach (var other in await dbContext.VoiceSpeakers.Where(s => s.UserId == user.Id).ToListAsync(cancellationToken))
		{
			other.UserId = null;
		}

		foreach (var track in await dbContext.VoiceTracks.Where(t => t.UserId == user.Id).ToListAsync(cancellationToken))
		{
			track.UserId = null;
		}

		return Result.Success;
	}

	/// <summary>Removes his goals, grenade levels and read receipts, and unassigns tactic players, tactic points and round comments.</summary>
	private async Task RemoveMembershipTracesAsync(Guid userId, CancellationToken cancellationToken)
	{
		dbContext.PlayerGoals.RemoveRange(
			await dbContext.PlayerGoals.Where(g => g.UserId == userId).ToListAsync(cancellationToken));
		dbContext.NadeSkills.RemoveRange(
			await dbContext.NadeSkills.Where(s => s.UserId == userId).ToListAsync(cancellationToken));
		dbContext.ReadReceipts.RemoveRange(
			await dbContext.ReadReceipts.Where(r => r.UserId == userId).ToListAsync(cancellationToken));

		foreach (var player in await dbContext.TacticPlayers.Where(p => p.AssignedUserId == userId).ToListAsync(cancellationToken))
		{
			player.AssignedUserId = null;
		}

		foreach (var point in await dbContext.TacticPoints.Where(p => p.AssignedUserId == userId).ToListAsync(cancellationToken))
		{
			point.AssignedUserId = null;
		}

		foreach (var comment in await dbContext.RoundComments.Where(c => c.TaggedUserId == userId).ToListAsync(cancellationToken))
		{
			comment.TaggedUserId = null;
		}
	}

	/// <summary>Removes the metrics of the current and every earlier SteamID64, except ids another account holds now.</summary>
	private async Task RemoveMetricsAsync(User user, CancellationToken cancellationToken)
	{
		var ownIds = user.PreviousSteamIds.Append(user.SteamId64).OfType<string>().Distinct().ToList();

		if (ownIds.Count == 0)
		{
			return;
		}

		var takenIds = await dbContext.Users.AsNoTracking()
			.Where(u => u.Id != user.Id && u.SteamId64 != null && ownIds.Contains(u.SteamId64))
			.Select(u => u.SteamId64!)
			.ToListAsync(cancellationToken);

		var steamIds = ownIds.Except(takenIds)
			.Select(id => long.TryParse(id, out var parsed) ? parsed : (long?)null)
			.OfType<long>()
			.ToList();

		dbContext.PlayerMatchMetrics.RemoveRange(
			await dbContext.PlayerMatchMetrics.Where(m => steamIds.Contains(m.SteamId64)).ToListAsync(cancellationToken));
	}

	#endregion
}
