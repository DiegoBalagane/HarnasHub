using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Nades.SetNadeSkill;

/// <summary>Declares the signed-in member's level with a grenade; a null <paramref name="Level"/> withdraws it.</summary>
public record SetNadeSkillCommand(Guid NadeId, NadeSkillLevel? Level) : IRequest<ErrorOr<Success>>;
