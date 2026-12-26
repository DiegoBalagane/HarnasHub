#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadeVideo;

/// <summary>A temporary address the browser can stream the film from.</summary>
public record GetNadeVideoQuery(Guid NadeId) : IRequest<ErrorOr<NadeVideoLink>>;

/// <summary>Signed storage address and the moment it stops working.</summary>
public record NadeVideoLink(string Url, DateTime ExpiresAtUtc);
