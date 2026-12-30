using ErrorOr;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Nades.UpdateNadePosition;

/// <summary>Sets or clears a nade entry's spots on its map's radar. <paramref name="X"/>/<paramref name="Y"/> is the landing
/// spot; both null clears the pin and the throw spot. <paramref name="ThrowX"/>/<paramref name="ThrowY"/> is where it is
/// thrown from; both null keeps the stored one.</summary>
public record UpdateNadePositionCommand(Guid NadeId, float? X, float? Y, float? ThrowX = null, float? ThrowY = null)
	: IRequest<ErrorOr<NadeEntryDto>>;
