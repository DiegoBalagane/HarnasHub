#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Nades.GetNadeVideoUsage;

/// <summary>How much of the team's video space is taken.</summary>
public record GetNadeVideoUsageQuery : IRequest<ErrorOr<NadeVideoUsage>>;

/// <summary>Stored bytes, the team limit and the number of films.</summary>
public record NadeVideoUsage(long UsedBytes, long LimitBytes, int Count);
