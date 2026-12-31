#region Usings

using HarnasHub.Api.Common;
using HarnasHub.Application.Common.Querying;
using HarnasHub.Application.Features.Voice.DeleteMyVoiceTracks;
using HarnasHub.Application.Features.Voice.DeleteVoiceRecording;
using HarnasHub.Application.Features.Voice.DeleteVoiceTrack;
using HarnasHub.Application.Features.Voice.GetVoiceRecording;
using HarnasHub.Application.Features.Voice.GetVoiceRecordings;
using HarnasHub.Application.Features.Voice.GetVoiceSpeakers;
using HarnasHub.Application.Features.Voice.GetVoiceStatus;
using HarnasHub.Application.Features.Voice.StartVoiceRecording;
using HarnasHub.Application.Features.Voice.StopVoiceRecording;
using HarnasHub.Application.Features.Voice.UpdateVoiceRecording;
using HarnasHub.Application.Features.Voice.UpdateVoiceSpeaker;
using HarnasHub.Application.Features.Voice.UpdateVoiceTrack;
using MediatR;

#endregion

namespace HarnasHub.Api.Endpoints.Voice;

/// <summary>Voice recordings under /api/voice. Listening is for the team; starting, stopping, keeping, naming and removing
/// whole recordings is for Coach/Manager.</summary>
public class VoiceEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/voice").WithTags("Voice").RequireAuthorization(AuthorizationPolicies.TeamMember);
		var staff = group.MapGroup("/").RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapGet("/status", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetVoiceStatusQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		group.MapGet("/recordings", async (
			Guid? matchResultId, int? limit, int? offset, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetVoiceRecordingsQuery(matchResultId, limit, offset), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		}).WithListLimit(ListLimits.VoiceRecordings);

		group.MapGet("/recordings/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetVoiceRecordingQuery(id), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		// The handler lets a person remove only their own voice, unless they are staff.
		group.MapDelete("/tracks/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteVoiceTrackCommand(id), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		group.MapDelete("/my-tracks", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteMyVoiceTracksCommand(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		staff.MapPost("/recordings", async (StartVoiceRecordingRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new StartVoiceRecordingCommand(request.ChannelId), cancellationToken);
			return result.Match(success => Results.Ok(new { id = success }), errors => errors.ToProblemResult());
		});

		staff.MapPost("/recordings/stop", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new StopVoiceRecordingCommand(), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		staff.MapPatch("/recordings/{id:guid}", async (
			Guid id, UpdateVoiceRecordingRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var command = new UpdateVoiceRecordingCommand(id, request.KeepForever, request.LinkedMatchIds);
			var result = await sender.Send(command, cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		staff.MapDelete("/recordings/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteVoiceRecordingCommand(id), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		staff.MapPatch("/tracks/{id:guid}", async (
			Guid id, AssignVoiceRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateVoiceTrackCommand(id, request.UserId, request.Alias), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});

		staff.MapGet("/speakers", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetVoiceSpeakersQuery(), cancellationToken);
			return result.Match(success => Results.Ok(success), errors => errors.ToProblemResult());
		});

		staff.MapPatch("/speakers/{id:guid}", async (
			Guid id, AssignVoiceRequest request, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateVoiceSpeakerCommand(id, request.UserId, request.Alias), cancellationToken);
			return result.Match(_ => Results.NoContent(), errors => errors.ToProblemResult());
		});
	}

	#endregion
}

/// <summary>Channel to record.</summary>
public record StartVoiceRecordingRequest(string ChannelId);

/// <summary>Changes to a recording; a missing field stays as it is.</summary>
public record UpdateVoiceRecordingRequest(bool? KeepForever, IReadOnlyList<Guid>? LinkedMatchIds);

/// <summary>Who a voice is: a team member or a typed name; both null restores the automatic name.</summary>
public record AssignVoiceRequest(Guid? UserId, string? Alias);
