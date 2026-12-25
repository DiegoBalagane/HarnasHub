using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Roster.FindFaceitNickname;

/// <summary>Looks up the FACEIT nickname behind a member's SteamID64; saves nothing. Manager only — enforced at the endpoint.</summary>
public record FindFaceitNicknameQuery(Guid UserId) : IRequest<ErrorOr<FaceitNicknameDto>>;

/// <summary>A FACEIT nickname proposed to the Manager, who saves it (or not).</summary>
public record FaceitNicknameDto(string Nickname);
