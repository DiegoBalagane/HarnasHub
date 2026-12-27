using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.Nades.GetNadeSkills;

/// <summary>Who knows or practises which grenade, across the whole library.</summary>
public record GetNadeSkillsQuery : IRequest<ErrorOr<List<NadeSkillDto>>>;

/// <summary>One member's level with one grenade; <paramref name="Level"/> is the enum name.</summary>
public record NadeSkillDto(Guid NadeEntryId, Guid UserId, string Name, string Level);
