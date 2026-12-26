#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Removes the stored objects of a grenade video.</summary>
public static class NadeVideoFiles
{
	#region Public Methods

	/// <summary>Deletes film and poster; a failure is only logged, the hourly cleanup removes what is left.</summary>
	public static async Task DeleteAsync(IFileStorage storage, Guid videoId, ILogger logger)
	{
		if (!storage.IsConfigured)
		{
			return;
		}

		foreach (var key in new[] { StorageKeys.NadeVideo(videoId), StorageKeys.NadePoster(videoId) })
		{
			try
			{
				await storage.DeleteAsync(key, CancellationToken.None);
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Nie udało się usunąć pliku {Key}", key);
			}
		}
	}

	#endregion
}
