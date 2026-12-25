using ErrorOr;
using HarnasHub.Application.Features.Roster.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Roster.SetSteamId64;

/// <summary>Sets (or, with a null/blank value, clears) a team member's SteamID64. Manager only — enforced at the
/// endpoint — as the fallback when a player cannot connect Steam. Changing the value removes Steam's confirmation.
/// <paramref name="PreviousBelongedToMember"/> says the replaced manual value was really theirs, not a typo.</summary>
public record SetSteamId64Command(Guid UserId, string? SteamId64, bool PreviousBelongedToMember = false) : IRequest<ErrorOr<TeamMemberDto>>;
