#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Nades.DeleteNadeVideo;

/// <summary>Removes a nade entry's own video; the entry stays.</summary>
public record DeleteNadeVideoCommand(Guid NadeId) : IRequest<ErrorOr<Success>>;
