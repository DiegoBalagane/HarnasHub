#region Usings

using ErrorOr;
using HarnasHub.Application.Features.Nades.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Nades.UploadNadeVideo;

/// <summary>Attaches a compressed film and its poster to a nade entry, replacing an earlier one.</summary>
public record UploadNadeVideoCommand(Guid NadeId, byte[] Video, byte[] Poster) : IRequest<ErrorOr<NadeEntryDto>>;
