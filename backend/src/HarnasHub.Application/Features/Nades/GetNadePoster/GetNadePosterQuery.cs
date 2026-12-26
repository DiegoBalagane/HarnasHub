#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadePoster;

/// <summary>The poster of a specific video of a nade entry; a replaced video's poster is no longer found.</summary>
public record GetNadePosterQuery(Guid NadeId, Guid VideoId) : IRequest<ErrorOr<Stream>>;
