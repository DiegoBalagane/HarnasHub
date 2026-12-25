using ErrorOr;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.Nades.GetNades;

/// <summary>Returns nade entries, optionally filtered by map and/or grenade type.</summary>
public record GetNadesQuery(MapName? MapName, GrenadeType? Type, int? Limit = null, int? Offset = null) : IRequest<ErrorOr<List<NadeEntryDto>>>;
