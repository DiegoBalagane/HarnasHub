#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Reads the team's pinned library nades of a map, the form grenade comparisons work on.</summary>
public static class LibraryNadeLoader
{
	#region Public Methods

	/// <summary>Nades with a landing pin on <paramref name="map"/>; empty when the map is unknown.</summary>
	public static async Task<IReadOnlyList<LibraryNade>> LoadAsync(IApplicationDbContext dbContext, MapName? map, CancellationToken cancellationToken)
	{
		if (map is not { } name)
		{
			return [];
		}

		return await dbContext.NadeEntries.AsNoTracking()
			.Where(n => n.MapName == name && n.LandingX != null && n.LandingY != null)
			.Select(n => new LibraryNade(n.Id, n.Type, n.Title, n.LandingX!.Value, n.LandingY!.Value))
			.ToListAsync(cancellationToken);
	}

	#endregion
}
