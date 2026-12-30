#region Usings

using ErrorOr;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Nades.UpdateNade;

/// <summary>Replaces the editable fields of a nade entry. The map stays fixed because the radar pin belongs to it.
/// An empty <paramref name="Title"/> asks for the automatic name.</summary>
public record UpdateNadeCommand(
	Guid NadeId,
	GrenadeType Type,
	string? Title,
	MapSide? Side,
	string? Description,
	string? YoutubeUrl) : IRequest<ErrorOr<NadeEntryDto>>;
