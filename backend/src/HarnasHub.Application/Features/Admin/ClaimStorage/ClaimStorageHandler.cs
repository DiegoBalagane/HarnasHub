#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Admin.ClaimStorage;

/// <summary>Handles <see cref="ClaimStorageCommand"/>.</summary>
public class ClaimStorageHandler(IStorageOwnership storageOwnership)
	: IRequestHandler<ClaimStorageCommand, ErrorOr<ClaimStorageDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<ClaimStorageDto>> Handle(ClaimStorageCommand request, CancellationToken cancellationToken)
	{
		var state = await storageOwnership.ClaimAsync(cancellationToken);

		return state == StorageOwnershipState.Owned
			? new ClaimStorageDto(state)
			: Error.Failure("Admin.StorageNotClaimed", $"Nie udało się przejąć magazynu: {state.Describe()}");
	}

	#endregion
}
