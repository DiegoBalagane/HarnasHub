using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using HarnasHub.Core.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Api.Common;

/// <summary>
/// Checks every valid token against the account as it is now: a token outlives a removed account or a changed role
/// by weeks, so the signature alone must not grant access.
/// </summary>
public static class CurrentAccountValidation
{
	#region Public Methods

	/// <summary>Rejects the token of a removed account and replaces its role claims with the stored ones.</summary>
	public static async Task ValidateAsync(TokenValidatedContext context)
	{
		var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
			?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

		if (context.Principal?.Identity is not ClaimsIdentity identity || !Guid.TryParse(subject, out var userId))
		{
			context.Fail("Token bez identyfikatora użytkownika.");
			return;
		}

		var dbContext = context.HttpContext.RequestServices.GetRequiredService<IApplicationDbContext>();
		var account = await dbContext.Users
			.AsNoTracking()
			.Where(user => user.Id == userId)
			.Select(user => new { user.AccessLevel, user.IsCoach, user.SessionVersion })
			.FirstOrDefaultAsync(context.HttpContext.RequestAborted);

		if (account is null)
		{
			context.Fail("Konto nie istnieje.");
			return;
		}

		// A token from before versions were recorded counts as version 0, so introducing them signed nobody out.
		var tokenVersion = int.TryParse(identity.FindFirst(SessionRules.VersionClaim)?.Value, out var version) ? version : 0;
		if (tokenVersion != account.SessionVersion)
		{
			context.Fail("Sesja została zakończona.");
			return;
		}

		ApplyRoles(identity, account.AccessLevel, account.IsCoach);
	}

	/// <summary>Writes the role claims the way the token generator does: access level first, then "Coach".</summary>
	public static void ApplyRoles(ClaimsIdentity identity, AccessLevel accessLevel, bool isCoach)
	{
		foreach (var claim in identity.FindAll(identity.RoleClaimType).ToList())
		{
			identity.RemoveClaim(claim);
		}

		identity.AddClaim(new Claim(identity.RoleClaimType, accessLevel.ToString()));

		// A Guest never carries the coach role, whatever the stored tag says: it alone would pass the TeamMember policy.
		if (isCoach && accessLevel != AccessLevel.Guest)
		{
			identity.AddClaim(new Claim(identity.RoleClaimType, "Coach"));
		}
	}

	#endregion
}
