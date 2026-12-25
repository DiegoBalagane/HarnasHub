using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.AnalysisBoards.Shared;

/// <summary>Removal of a board's background image from storage.</summary>
public static class BoardBackgrounds
{
	#region Public Methods

	/// <summary>Deletes the object unless another board uses it; a stored key that is not a board background is left alone.</summary>
	public static async Task DeleteIfUnusedAsync(
		IApplicationDbContext dbContext, IFileStorage fileStorage, Guid boardId, string objectKey, CancellationToken cancellationToken)
	{
		if (!StorageKeys.IsBoardImage(objectKey)
			|| await dbContext.AnalysisBoards.AnyAsync(b => b.Id != boardId && b.BackgroundImageObjectKey == objectKey, cancellationToken))
		{
			return;
		}

		await fileStorage.DeleteAsync(objectKey, cancellationToken);
	}

	#endregion
}
