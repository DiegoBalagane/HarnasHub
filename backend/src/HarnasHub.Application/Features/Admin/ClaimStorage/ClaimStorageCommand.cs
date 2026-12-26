#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Admin.ClaimStorage;

/// <summary>A manager's confirmation that the file bucket belongs to this environment only (Manager only, enforced by the
/// endpoint).</summary>
public record ClaimStorageCommand : IRequest<ErrorOr<ClaimStorageDto>>;

/// <summary>State of the bucket after the claim.</summary>
public record ClaimStorageDto(StorageOwnershipState StorageOwnership);
