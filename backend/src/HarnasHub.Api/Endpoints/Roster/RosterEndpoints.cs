using HarnasHub.Api.Common;
using HarnasHub.Application.Features.Roster.FindFaceitNickname;
using HarnasHub.Application.Features.Roster.DeleteTeamMember;
using HarnasHub.Application.Features.Roster.GetRoster;
using HarnasHub.Application.Features.Roster.UpdateOwnNickname;
using HarnasHub.Application.Features.Roster.UpdateOwnPinColor;
using HarnasHub.Application.Features.Roster.UpdateOwnPinMark;
using HarnasHub.Application.Features.Roster.UnlinkOwnSteam;
using HarnasHub.Application.Features.Roster.SetIsCoach;
using HarnasHub.Application.Features.Roster.SetPinColor;
using HarnasHub.Application.Features.Roster.SetSecondaryTeamRoles;
using HarnasHub.Application.Features.Roster.SetFaceitNickname;
using HarnasHub.Application.Features.Roster.SetSteamId64;
using HarnasHub.Application.Features.Roster.SetVisibility;
using HarnasHub.Application.Features.Roster.UpdateAccessLevel;
using HarnasHub.Application.Features.Roster.UpdateRosterSlot;
using HarnasHub.Application.Features.Roster.UpdateTeamRole;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Api.Endpoints.Roster;

/// <summary>Team roster endpoints under /api/roster.</summary>
public class RosterEndpoints : IEndpoint
{
	#region Public Methods

	public static void MapEndpoints(IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/roster").WithTags("Roster").RequireAuthorization(AuthorizationPolicies.TeamMember);

		group.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new GetRosterQuery(), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		});

		// Registered before the "/{userId:guid}/..." routes for readability; the literal "me" segment also fails
		// the :guid constraint, so ASP.NET Core routing never treats the two as ambiguous.
		group.MapPatch("/me/nickname", async (
			UpdateOwnNicknameRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateOwnNicknameCommand(request.Nickname), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		});

		group.MapPatch("/me/pin-color", async (
			UpdateOwnPinColorRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateOwnPinColorCommand(request.PinColor), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		});

		group.MapPatch("/me/pin-mark", async (
			UpdateOwnPinMarkRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateOwnPinMarkCommand(request.PinMark), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		});

		group.MapDelete("/me/steam-id", async (bool? previousBelongedToMember, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UnlinkOwnSteamCommand(previousBelongedToMember ?? false), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		});

		// Kept for app versions still open in a browser or PWA; remove in a later release.
		group.MapPatch("/me/steam-id", () => Results.Problem(
			statusCode: StatusCodes.Status410Gone,
			title: "Roster.SteamIdSelfServiceRemoved",
			detail: "Odśwież aplikację, aby połączyć konto Steam."));

		group.MapPatch("/{userId:guid}/team-role", async (
			Guid userId,
			UpdateTeamRoleRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateTeamRoleCommand(userId, request.TeamRole), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapPatch("/{userId:guid}/secondary-team-roles", async (
			Guid userId,
			SetSecondaryTeamRolesRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetSecondaryTeamRolesCommand(userId, request.TeamRoles), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapPatch("/{userId:guid}/roster-slot", async (
			Guid userId,
			UpdateRosterSlotRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateRosterSlotCommand(userId, request.RosterSlot), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Coach", "Manager"));

		group.MapPatch("/{userId:guid}/pin-color", async (
			Guid userId,
			SetPinColorRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetPinColorCommand(userId, request.PinColor), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapPatch("/{userId:guid}/steam-id", async (
			Guid userId,
			SetSteamId64Request request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetSteamId64Command(userId, request.SteamId64, request.PreviousBelongedToMember), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapPatch("/{userId:guid}/role", async (
			Guid userId,
			UpdateAccessLevelRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new UpdateAccessLevelCommand(userId, request.Role), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapPatch("/{userId:guid}/visibility", async (
			Guid userId,
			SetVisibilityRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetVisibilityCommand(userId, request.ShowInStats, request.ShowInCalendar), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapGet("/{userId:guid}/faceit-lookup", async (Guid userId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new FindFaceitNicknameQuery(userId), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapPatch("/{userId:guid}/faceit-nickname", async (
			Guid userId,
			SetFaceitNicknameRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetFaceitNicknameCommand(userId, request.Nickname), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapDelete("/{userId:guid}", async (Guid userId, ISender sender, CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new DeleteTeamMemberCommand(userId), cancellationToken);

			return result.Match(
				success => Results.NoContent(),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));

		group.MapPatch("/{userId:guid}/is-coach", async (
			Guid userId,
			SetIsCoachRequest request,
			ISender sender,
			CancellationToken cancellationToken) =>
		{
			var result = await sender.Send(new SetIsCoachCommand(userId, request.IsCoach), cancellationToken);

			return result.Match(
				success => Results.Ok(success),
				errors => errors.ToProblemResult());
		}).RequireAuthorization(policy => policy.RequireRole("Manager"));
	}

	#endregion
}

/// <summary>Request body for PATCH /api/roster/{userId}/role; the property stays named "role" to keep the existing wire contract.</summary>
public record UpdateAccessLevelRequest(AccessLevel Role);

/// <summary>Request body for PATCH /api/roster/{userId}/is-coach; toggles the team's coach tag, independent of access level.</summary>
public record SetIsCoachRequest(bool IsCoach);

/// <summary>Request body for PATCH /api/roster/{userId}/team-role; a null role clears the assignment.</summary>
public record UpdateTeamRoleRequest(TeamRole? TeamRole);

/// <summary>Request body for PATCH /api/roster/{userId}/roster-slot; a null value clears the assignment.</summary>
public record UpdateRosterSlotRequest(RosterSlot? RosterSlot);

/// <summary>Request body for PATCH /api/roster/me/nickname; a null/blank nickname clears it back to the Discord name.</summary>
public record UpdateOwnNicknameRequest(string? Nickname);

/// <summary>Request body for PATCH /api/roster/me/pin-color; a null value clears it.</summary>
public record UpdateOwnPinColorRequest(PinColor? PinColor);

/// <summary>Request body for PATCH /api/roster/me/pin-mark; a null/blank value clears it.</summary>
public record UpdateOwnPinMarkRequest(string? PinMark);

/// <summary>Request body for PATCH /api/roster/{userId}/pin-color; a null value clears it.</summary>
public record SetPinColorRequest(PinColor? PinColor);

/// <summary>Request body for PATCH /api/roster/{userId}/steam-id; a null/blank value clears it.</summary>
public record SetSteamId64Request(string? SteamId64, bool PreviousBelongedToMember = false);

/// <summary>Request body for PATCH /api/roster/{userId}/secondary-team-roles; replaces the full set.</summary>
public record SetSecondaryTeamRolesRequest(List<TeamRole> TeamRoles);

/// <summary>Request body for PATCH /api/roster/{userId}/visibility; both flags are always sent.</summary>
public record SetVisibilityRequest(bool ShowInStats, bool ShowInCalendar);

/// <summary>Request body for PATCH /api/roster/{userId}/faceit-nickname; a null value clears it.</summary>
public record SetFaceitNicknameRequest(string? Nickname);
